using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;
using SmartBook.Persistencia.Data;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Aplicacion.Servicios.Implementaciones;
using SmartBook.Persistencia.Repositorios;
using SmartBook.Persistencia.Repositorios.Interfaces;
using SmartBook.Dominio.Entidades;
using SmartBook.Aplicacion.Options;
using BCrypt.Net;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SmartBook API",
        Version = "v1",
        Description = "API para gestión de libros, inventario, ventas y usuarios"
    });

    
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ejemplo: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("EmailOptions"));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));


var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>();
if (jwtOptions != null && !string.IsNullOrEmpty(jwtOptions.Key))
{
   
    var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger<Program>();
    logger.LogInformation("=== CONFIGURACIÓN JWT ===");
    logger.LogInformation("Issuer: {Issuer}", jwtOptions.Issuer);
    logger.LogInformation("Audience: {Audience}", jwtOptions.Audience);
    logger.LogInformation("Key length: {KeyLength}", jwtOptions.Key.Length);
    
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                var authHeader = context.Request.Headers["Authorization"].ToString();
                
                logger.LogInformation("=== MENSAJE RECIBIDO (OnMessageReceived) ===");
                logger.LogInformation("Authorization header completo: {Header}", authHeader ?? "VACÍO");
                logger.LogInformation("Request Path: {Path}", context.Request.Path);
                logger.LogInformation("Request Method: {Method}", context.Request.Method);
                
                
                if (string.IsNullOrEmpty(context.Token) && !string.IsNullOrEmpty(authHeader))
                {
                    if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Token = authHeader.Substring("Bearer ".Length).Trim();
                        logger.LogInformation(" Token extraído manualmente (primeros 50 chars): {Token}...", 
                            context.Token.Length > 50 ? context.Token.Substring(0, 50) : context.Token);
                    }
                    else
                    {
                        
                        context.Token = authHeader.Trim();
                        logger.LogInformation(" Token sin prefijo Bearer, usando completo: {Token}...", 
                            context.Token.Length > 50 ? context.Token.Substring(0, 50) : context.Token);
                    }
                }
                else if (!string.IsNullOrEmpty(context.Token))
                {
                    logger.LogInformation(" Token ya extraído automáticamente (primeros 50 chars): {Token}...", 
                        context.Token.Length > 50 ? context.Token.Substring(0, 50) : context.Token);
                }
                else
                {
                    logger.LogWarning(" No se pudo extraer el token del header Authorization");
                }
                
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogError("=== ERROR DE AUTENTICACIÓN JWT ===");
                logger.LogError("Excepción: {Exception}", context.Exception?.GetType().Name ?? "Sin excepción");
                logger.LogError("Mensaje: {Message}", context.Exception?.Message ?? "Sin mensaje");
                logger.LogError("Stack Trace: {StackTrace}", context.Exception?.StackTrace ?? "Sin stack trace");
                
                var authHeader = context.Request.Headers["Authorization"].ToString();
                if (!string.IsNullOrEmpty(authHeader))
                {
                    var tokenPart = authHeader.Replace("Bearer ", "").Substring(0, Math.Min(50, authHeader.Length));
                    logger.LogError("Token recibido (primeros 50 chars): {Token}...", tokenPart);
                }
                else
                {
                    logger.LogError(" No se recibió header Authorization");
                }
                
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                var userId = context.Principal?.FindFirst("UserId")?.Value;
                var roles = context.Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();
                var allClaims = context.Principal?.Claims.Select(c => $"{c.Type}={c.Value}").ToList() ?? new List<string>();
                
                logger.LogInformation("===  TOKEN JWT VALIDADO EXITOSAMENTE ===");
                logger.LogInformation("UserId: {UserId}", userId ?? "N/A");
                logger.LogInformation("Roles encontrados: {Roles}", string.Join(", ", roles));
                logger.LogInformation("Cantidad de roles: {Count}", roles.Count);
                logger.LogInformation("Todos los claims: {Claims}", string.Join(" | ", allClaims));
                logger.LogInformation("IsAuthenticated: {IsAuth}", context.Principal?.Identity?.IsAuthenticated ?? false);
                
                if (roles.Count == 0)
                {
                    logger.LogWarning(" ADVERTENCIA: El token NO tiene roles asignados!");
                    logger.LogWarning("Esto causará que todas las peticiones autorizadas fallen con 401.");
                }
                else
                {
                    logger.LogInformation(" Token tiene {Count} rol(es) asignado(s)", roles.Count);
                }
                
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogWarning("Challenge de autenticación. Error: {Error}, ErrorDescription: {ErrorDescription}", 
                    context.Error, 
                    context.ErrorDescription);
                return Task.CompletedTask;
            }
        };
    });
}

builder.Services.AddDbContext<SmartBookDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.")));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();


builder.Services.AddScoped<IVentaRepositorio, VentaRepositorio>();
builder.Services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<ILibroRepositorio, LibroRepositorio>();
builder.Services.AddScoped<IIngresoRepositorio, IngresoRepositorio>();
builder.Services.AddScoped<IRolRepositorio, RolRepositorio>();
builder.Services.AddScoped<IInventarioRepositorio, InventarioRepositorio>();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IInventarioServicio, InventarioServicio>();
builder.Services.AddScoped<IVentaServicio, VentaServicio>();
builder.Services.AddScoped<IUsuarioServicio, UsuarioServicio>();
builder.Services.AddScoped<IClienteServicio, ClienteServicio>();
builder.Services.AddScoped<ILibroServicio, LibroServicio>();
builder.Services.AddScoped<IIngresoServicio, IngresoServicio>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var servicios = scope.ServiceProvider;
        var logger = servicios.GetRequiredService<ILogger<Program>>();
        var unitOfWork = servicios.GetRequiredService<IUnitOfWork>();

        logger.LogInformation("Iniciando inicialización de datos...");

        try
        {
            var testConnection = await unitOfWork.Roles.GetAllAsync();
            logger.LogInformation("Conexión a la base de datos exitosa.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al conectar con la base de datos. Verifique la cadena de conexión.");
            throw;
        }

        var rolAdmin = await unitOfWork.Roles.GetByNombreAsync("Administrador");
        if (rolAdmin == null)
        {
            logger.LogInformation("Creando rol Administrador...");
            rolAdmin = new Rol
            {
                Nombre = "Administrador",
                Descripcion = "Acceso total",
                FechaCreacion = DateTime.UtcNow
            };
            await unitOfWork.Roles.AddAsync(rolAdmin);
            await unitOfWork.SaveChangesAsync();
            logger.LogInformation("Rol Administrador creado exitosamente.");
        }
        else
        {
            logger.LogInformation("Rol Administrador ya existe.");
        }

        var rolVendedor = await unitOfWork.Roles.GetByNombreAsync("Vendedor");
        if (rolVendedor == null)
        {
            logger.LogInformation("Creando rol Vendedor...");
            rolVendedor = new Rol
            {
                Nombre = "Vendedor",
                Descripcion = "Puede realizar ventas y gestionar inventario",
                FechaCreacion = DateTime.UtcNow
            };
            await unitOfWork.Roles.AddAsync(rolVendedor);
            await unitOfWork.SaveChangesAsync();
            logger.LogInformation("Rol Vendedor creado exitosamente.");
        }
        else
        {
            logger.LogInformation("Rol Vendedor ya existe.");
        }

        var existeAdmin = await unitOfWork.Usuarios.ExistsAsync(u => u.Identificacion == "000000001" || u.Nombres == "AdminCDI");
        if (!existeAdmin)
        {
            logger.LogInformation("Creando usuario administrador por defecto...");
            var admin = new Usuario
            {
                Identificacion = "000000001",
                Nombres = "AdminCDI",
                Email = "admin@cecar.edu.co",
                ContrasenaHash = BCrypt.Net.BCrypt.HashPassword("AdminCDI123!"),
                Activo = true,
                EmailConfirmado = true,
                FechaCreacion = DateTime.UtcNow
            };

            admin.RolUsuarios.Add(new RolUsuario
            {
                RolId = rolAdmin.Id,
                FechaAsignacion = DateTime.UtcNow
            });

            await unitOfWork.Usuarios.AddAsync(admin);
            await unitOfWork.SaveChangesAsync();
            logger.LogInformation("Usuario administrador creado exitosamente: admin@cecar.edu.co");
        }
        else
        {
            logger.LogInformation("Usuario administrador ya existe. Verificando roles...");
            var adminExistente = await unitOfWork.Usuarios.GetByEmailAsync("admin@cecar.edu.co");
            if (adminExistente != null)
            {
                logger.LogInformation("Usuario admin encontrado - ID: {Id}, Email: {Email}, Nombres: {Nombres}", 
                    adminExistente.Id, adminExistente.Email, adminExistente.Nombres);
                logger.LogInformation("Roles actuales del admin: {Roles}", 
                    string.Join(", ", adminExistente.RolUsuarios.Select(ru => ru.Rol.Nombre)));
                
                var tieneRolAdmin = adminExistente.RolUsuarios.Any(ru => ru.Rol.Nombre == "Administrador");
                if (!tieneRolAdmin)
                {
                    logger.LogWarning("El usuario admin no tiene el rol Administrador. Asignando rol...");
                    adminExistente.RolUsuarios.Add(new RolUsuario
                    {
                        RolId = rolAdmin.Id,
                        FechaAsignacion = DateTime.UtcNow
                    });
                    await unitOfWork.Usuarios.UpdateAsync(adminExistente);
                    await unitOfWork.SaveChangesAsync();
                    logger.LogInformation("Rol Administrador asignado al usuario admin.");
                }
                else
                {
                    logger.LogInformation("El usuario admin ya tiene el rol Administrador asignado correctamente.");
                }
            }
            else
            {
                logger.LogWarning("No se encontró el usuario admin con email admin@cecar.edu.co");
            }
        }

        logger.LogInformation("Inicialización de datos completada exitosamente.");
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error crítico al inicializar datos o conectar a la base de datos.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();