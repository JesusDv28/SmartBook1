using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Extensions;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Aplicacion.Validadores;
using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Excepciones;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class ClienteServicio : IClienteServicio
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ClienteServicio> _logger;

        public ClienteServicio(IUnitOfWork unitOfWork, ILogger<ClienteServicio> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<ClienteDto> CreateAsync(CrearClientePeticion dto)
        {
            
            var identificacionLimpia = ValidationHelper.CleanIdentification(dto.Identificacion);
            if (string.IsNullOrWhiteSpace(identificacionLimpia))
            {
                throw new ExcepcionReglaNegocio("La identificación es requerida.");
            }
            if (!ValidationHelper.IsValidColombianId(identificacionLimpia))
            {
                throw new ExcepcionReglaNegocio("La identificación no es válida. Debe ser una cédula colombiana válida (6-10 dígitos, solo números).");
            }

            
            if (string.IsNullOrWhiteSpace(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres son requeridos.");
            }
            if (!ValidationHelper.IsValidName(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres solo pueden contener letras, espacios y los caracteres especiales permitidos (guiones, apóstrofes, puntos). Mínimo 2 caracteres, máximo 200.");
            }

            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                throw new ExcepcionReglaNegocio("El correo electrónico es requerido.");
            }
            if (!ValidationHelper.IsValidEmail(dto.Email))
            {
                throw new ExcepcionReglaNegocio("El formato del correo electrónico no es válido.");
            }

            var celularLimpio = ValidationHelper.CleanPhoneNumber(dto.Celular);
            if (string.IsNullOrWhiteSpace(celularLimpio))
            {
                throw new ExcepcionReglaNegocio("El número de celular es requerido.");
            }
            if (!ValidationHelper.IsValidColombianPhone(celularLimpio))
            {
                throw new ExcepcionReglaNegocio("El número de celular no es válido. Debe tener 10 dígitos y comenzar con 3 (formato colombiano).");
            }

            
            if (!ValidationHelper.IsValidBirthDate(dto.FechaNacimiento))
            {
                throw new ExcepcionReglaNegocio("La fecha de nacimiento no es válida. No puede ser una fecha futura ni anterior a 1900.");
            }

            var edad = ValidationHelper.CalculateAge(dto.FechaNacimiento);
            if (edad < 14)
            {
                throw new ExcepcionReglaNegocio("No se pueden registrar clientes menores de 14 años.");
            }

            var existeIdentificacion = await _unitOfWork.Clientes.ExistsAsync(c => c.Identificacion.ToLower() == identificacionLimpia.ToLower());
            if (existeIdentificacion)
            {
                throw new ExcepcionReglaNegocio("Ya existe un cliente con esta identificación.");
            }
            var existeEmail = await _unitOfWork.Clientes.ExistsAsync(c => c.Email.ToLower() == dto.Email.ToLowerInvariant().Trim());
            if (existeEmail)
            {
                throw new ExcepcionReglaNegocio("Ya existe un cliente con este correo electrónico.");
            }
            var existeCelular = await _unitOfWork.Clientes.ExistsAsync(c => c.Celular == celularLimpio);
            if (existeCelular)
            {
                throw new ExcepcionReglaNegocio("Ya existe un cliente con este número de celular.");
            }

            var cliente = new Cliente
            {
                Identificacion = identificacionLimpia,
                Nombres = dto.Nombres.RemoveAccents().Sanitize(),
                Email = dto.Email.ToLowerInvariant().Trim(),
                Celular = celularLimpio,
                FechaNacimiento = dto.FechaNacimiento,
                FechaCreacion = DateTime.UtcNow
            };

            await _unitOfWork.Clientes.AddAsync(cliente);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Cliente creado: {Identificacion}", cliente.Identificacion);

            return new ClienteDto(
                cliente.Id,
                cliente.Identificacion,
                cliente.Nombres,
                cliente.Email,
                cliente.Celular,
                cliente.FechaNacimiento
            );
        }

        public async Task<ClienteDto?> GetByIdentificacionAsync(string identificacion)
        {
            var identificacionLimpia = ValidationHelper.CleanIdentification(identificacion);
            var cliente = await _unitOfWork.Clientes.GetByIdentificacionAsync(identificacionLimpia);

            if (cliente == null) return null;

            return new ClienteDto(
                cliente.Id,
                cliente.Identificacion,
                cliente.Nombres,
                cliente.Email,
                cliente.Celular,
                cliente.FechaNacimiento
            );
        }

        public async Task<IEnumerable<ClienteResumenDto>> SearchAsync(string? nombres)
        {
            var clientes = await _unitOfWork.Clientes.SearchAsync(nombres);

            return clientes.Select(c => new ClienteResumenDto(
                c.Id,
                c.Identificacion,
                c.Nombres,
                c.Email
            ));
        }

        public async Task<ClienteDto> UpdateAsync(string identificacion, ActualizarClientePeticion dto)
        {
            var identificacionLimpia = ValidationHelper.CleanIdentification(identificacion);
            var cliente = await _unitOfWork.Clientes.GetByIdentificacionAsync(identificacionLimpia);

            if (cliente == null)
            {
                throw new ExcepcionReglaNegocio("Cliente no encontrado.");
            }

            if (string.IsNullOrWhiteSpace(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres son requeridos.");
            }
            if (!ValidationHelper.IsValidName(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres solo pueden contener letras, espacios y los caracteres especiales permitidos (guiones, apóstrofes, puntos). Mínimo 2 caracteres, máximo 200.");
            }

            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                throw new ExcepcionReglaNegocio("El correo electrónico es requerido.");
            }
            if (!ValidationHelper.IsValidEmail(dto.Email))
            {
                throw new ExcepcionReglaNegocio("El formato del correo electrónico no es válido.");
            }

            var celularLimpio = ValidationHelper.CleanPhoneNumber(dto.Celular);
            if (string.IsNullOrWhiteSpace(celularLimpio))
            {
                throw new ExcepcionReglaNegocio("El número de celular es requerido.");
            }
            if (!ValidationHelper.IsValidColombianPhone(celularLimpio))
            {
                throw new ExcepcionReglaNegocio("El número de celular no es válido. Debe tener 10 dígitos y comenzar con 3 (formato colombiano).");
            }

            if (!ValidationHelper.IsValidBirthDate(dto.FechaNacimiento))
            {
                throw new ExcepcionReglaNegocio("La fecha de nacimiento no es válida. No puede ser una fecha futura ni anterior a 1900.");
            }

            var edad = ValidationHelper.CalculateAge(dto.FechaNacimiento);
            if (edad < 14)
            {
                throw new ExcepcionReglaNegocio("No se pueden registrar clientes menores de 14 años.");
            }

            
            var emailNormalizado = dto.Email.ToLowerInvariant().Trim();
            if (cliente.Email != emailNormalizado)
            {
                var existeEmail = await _unitOfWork.Clientes.ExistsAsync(c => c.Email.ToLower() == emailNormalizado);
                if (existeEmail)
                {
                    throw new ExcepcionReglaNegocio("Ya existe un cliente con este correo electrónico.");
                }
            }

            if (cliente.Celular != celularLimpio)
            {
                var existeCelular = await _unitOfWork.Clientes.ExistsAsync(c => c.Celular == celularLimpio);
                if (existeCelular)
                {
                    throw new ExcepcionReglaNegocio("Ya existe un cliente con este número de celular.");
                }
            }

            cliente.Nombres = dto.Nombres.RemoveAccents().Sanitize();
            cliente.Email = emailNormalizado;
            cliente.Celular = celularLimpio;
            cliente.FechaNacimiento = dto.FechaNacimiento;
            cliente.FechaActualizacion = DateTime.UtcNow;

            await _unitOfWork.Clientes.UpdateAsync(cliente);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Cliente actualizado: {Identificacion}", cliente.Identificacion);

            return new ClienteDto(
                cliente.Id,
                cliente.Identificacion,
                cliente.Nombres,
                cliente.Email,
                cliente.Celular,
                cliente.FechaNacimiento
            );
        }
    }
}
