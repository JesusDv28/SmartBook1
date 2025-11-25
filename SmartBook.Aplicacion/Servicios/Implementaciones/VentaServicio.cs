using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Extensions;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Excepciones;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class VentaServicio : IVentaServicio
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly ILogger<VentaServicio> _logger;

        public VentaServicio(
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<VentaServicio> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<VentaDto> CreateAsync(CrearVentaPeticion dto, int usuarioId, string baseUrl)
        {
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var cliente = await _unitOfWork.Clientes.GetByIdAsync(dto.ClienteId);
                if (cliente == null)
                {
                    throw new ExcepcionReglaNegocio("Cliente no encontrado.");
                }

                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(usuarioId);
                if (usuario == null)
                {
                    throw new ExcepcionReglaNegocio("Usuario no encontrado.");
                }

            if (dto.Detalles == null || !dto.Detalles.Any())
            {
                throw new ExcepcionReglaNegocio("La venta debe tener al menos un detalle.");
            }

            var venta = new Venta
            {
                NumeroReciboPago = dto.NumeroReciboPago.Sanitize(),
                Fecha = DateTime.UtcNow,
                ClienteId = dto.ClienteId,
                UsuarioId = usuarioId,
                Observaciones = dto.Observaciones?.Sanitize(),
                Total = 0,
                FechaCreacion = DateTime.UtcNow
            };

            var detallesVenta = new List<DetalleVenta>();
            decimal totalVenta = 0;

            foreach (var detalleDto in dto.Detalles)
            {
                if (detalleDto.Unidades <= 0)
                {
                    throw new ExcepcionReglaNegocio("Las unidades deben ser mayores que 0.");
                }

                var libro = await _unitOfWork.Libros.GetByIdAsync(detalleDto.LibroId);
                if (libro == null)
                {
                    throw new ExcepcionReglaNegocio($"Libro con ID {detalleDto.LibroId} no encontrado.");
                }

                Inventario? inventario = null;
                string loteUsado = detalleDto.Lote;

                if (!string.IsNullOrWhiteSpace(detalleDto.Lote) && detalleDto.Lote != "string")
                {
                    inventario = await _unitOfWork.Inventarios.GetByLibroAndLoteAsync(detalleDto.LibroId, detalleDto.Lote);
                }

              
                if (inventario == null || inventario.UnidadesDisponibles < detalleDto.Unidades)
                {
                    inventario = await _unitOfWork.Inventarios.GetAvailableLoteForBookAsync(detalleDto.LibroId, detalleDto.Unidades);

                    if (inventario != null)
                    {
                        loteUsado = inventario.Lote;
                        _logger.LogInformation("Lote automático seleccionado para libro {LibroId}: {Lote}", detalleDto.LibroId, loteUsado);
                    }
                }

                if (inventario == null || inventario.UnidadesDisponibles < detalleDto.Unidades)
                {
                    var inventariosDisponibles = await _unitOfWork.Inventarios.GetByLibroIdWithStockAsync(detalleDto.LibroId);
                    var inventariosList = inventariosDisponibles.ToList();
                    var stockDisponibleTotal = inventariosList.Sum(i => i.UnidadesDisponibles);

                    if (!inventariosList.Any() && libro.Stock > 0)
                    {
                        _logger.LogWarning("No hay registros de inventario para el libro {LibroId} ({Nombre}), pero tiene stock de {Stock}. Creando inventario automáticamente.",
                            detalleDto.LibroId, libro.Nombre, libro.Stock);

                        var ingresos = await _unitOfWork.Ingresos.SearchAsync(null, null, null, detalleDto.LibroId);
                        var ultimoIngreso = ingresos.OrderByDescending(i => i.Fecha).FirstOrDefault();

                        string loteGenerado;
                        if (ultimoIngreso != null)
                        {
                            loteUsado = ultimoIngreso.Lote;
                            loteGenerado = ultimoIngreso.Lote;
                        }
                        else
                        {
                            var year = DateTime.UtcNow.Year;
                            loteGenerado = $"{year}-SINCRONIZADO";
                            loteUsado = loteGenerado;
                        }

                        inventario = new Inventario
                        {
                            LibroId = detalleDto.LibroId,
                            Lote = loteGenerado,
                            UnidadesDisponibles = libro.Stock,
                            UnidadesVendidas = 0,
                            FechaCreacion = DateTime.UtcNow
                        };

                        await _unitOfWork.Inventarios.AddAsync(inventario);
                        _logger.LogInformation("Inventario creado automáticamente para libro {LibroId} con lote {Lote} y {Unidades} unidades",
                            detalleDto.LibroId, loteGenerado, libro.Stock);
                    }
                    else if (stockDisponibleTotal < detalleDto.Unidades)
                    {
                        var lotesInfo = inventariosList.Any()
                            ? string.Join(", ", inventariosList.Select(i => $"{i.Lote} ({i.UnidadesDisponibles} unidades)"))
                            : "No hay lotes disponibles";

                        throw new ExcepcionReglaNegocio($"Stock insuficiente para el libro {libro.Nombre}. Stock total disponible: {stockDisponibleTotal}, Solicitado: {detalleDto.Unidades}. " +
                            $"Lotes disponibles: {lotesInfo}");
                    }
                    else
                    {
                        inventario = inventariosList
                            .Where(i => i.UnidadesDisponibles >= detalleDto.Unidades)
                            .OrderByDescending(i => i.UnidadesDisponibles)
                            .FirstOrDefault();

                        if (inventario == null)
                        {
                            inventario = inventariosList
                                .OrderByDescending(i => i.UnidadesDisponibles)
                                .FirstOrDefault();

                            if (inventario != null)
                            {
                                _logger.LogWarning("Stock distribuido en múltiples lotes. Usando lote {Lote} con {Unidades} unidades disponibles (se requieren {Requeridas})",
                                    inventario.Lote, inventario.UnidadesDisponibles, detalleDto.Unidades);
                                loteUsado = inventario.Lote;
                            }
                        }
                        else
                        {
                            loteUsado = inventario.Lote;
                        }
                    }
                }

                if (inventario == null)
                {
                    throw new ExcepcionReglaNegocio($"No se encontró inventario disponible para el libro {libro.Nombre}.");
                }

                if (inventario.UnidadesDisponibles < detalleDto.Unidades)
                {
                    throw new ExcepcionReglaNegocio($"Stock insuficiente para el libro {libro.Nombre} en el lote {loteUsado}. Disponible: {inventario.UnidadesDisponibles}, Solicitado: {detalleDto.Unidades}");
                }

                var ingresosPorLote = await _unitOfWork.Ingresos.SearchAsync(null, null, loteUsado, detalleDto.LibroId);
                var ingreso = ingresosPorLote.OrderByDescending(i => i.Fecha).FirstOrDefault();

                if (ingreso == null)
                {
                    var todosIngresos = await _unitOfWork.Ingresos.SearchAsync(null, null, null, detalleDto.LibroId);
                    ingreso = todosIngresos.OrderByDescending(i => i.Fecha).FirstOrDefault();
                }

                if (ingreso == null)
                {
                    throw new ExcepcionReglaNegocio($"No se encontró información de precio para el libro {libro.Nombre}. Por favor, registre un ingreso con precio de venta antes de realizar la venta.");
                }

                var valorUnitario = ingreso.ValorVentaPublico;
                var subtotal = valorUnitario * detalleDto.Unidades;
                totalVenta += subtotal;

                var detalle = new DetalleVenta
                {
                    LibroId = detalleDto.LibroId,
                    Lote = loteUsado,
                    Unidades = detalleDto.Unidades,
                    ValorUnitario = valorUnitario,
                    Subtotal = subtotal,
                    FechaCreacion = DateTime.UtcNow
                };

                detallesVenta.Add(detalle);

                inventario.UnidadesDisponibles -= detalleDto.Unidades;
                inventario.UnidadesVendidas += detalleDto.Unidades;
                inventario.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Inventarios.UpdateAsync(inventario);

             
                libro.Stock -= detalleDto.Unidades;
                libro.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Libros.UpdateAsync(libro);
            }

            venta.Total = totalVenta;
            venta.Detalles = detallesVenta;

            await _unitOfWork.Ventas.AddAsync(venta);
            await _unitOfWork.SaveChangesAsync();

            var librosAfectados = dto.Detalles.Select(d => d.LibroId).Distinct();
            foreach (var libroId in librosAfectados)
            {
                var libroAfectado = await _unitOfWork.Libros.GetByIdAsync(libroId);
                if (libroAfectado != null)
                {
                    var stockReal = await _unitOfWork.Inventarios.GetStockTotalByLibroIdAsync(libroId);
                    if (libroAfectado.Stock != stockReal)
                    {
                        _logger.LogInformation("Sincronizando stock después de venta. Libro {LibroId}, Stock anterior: {StockAnterior}, Stock real: {StockReal}",
                            libroId, libroAfectado.Stock, stockReal);
                        libroAfectado.Stock = stockReal;
                        libroAfectado.FechaActualizacion = DateTime.UtcNow;
                        await _unitOfWork.Libros.UpdateAsync(libroAfectado);
                    }
                }
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            var ventaCompleta = await _unitOfWork.Ventas.GetWithDetailsAsync(venta.Id);
            if (ventaCompleta != null)
            {
                var pdfContent = GeneratePdf(ventaCompleta);
                await _emailService.SendVentaNotificationAsync(
                    cliente.Email,
                    cliente.Nombres,
                    pdfContent,
                    venta.NumeroReciboPago
                );
            }

            _logger.LogInformation("Venta creada: {Id}, Cliente: {ClienteId}, Total: {Total}", venta.Id, dto.ClienteId, totalVenta);

            if (ventaCompleta == null)
            {
                ventaCompleta = await _unitOfWork.Ventas.GetWithDetailsAsync(venta.Id);
            }

            var ventaDto = ventaCompleta != null
                ? new VentaDto(
                    ventaCompleta.Id,
                    ventaCompleta.NumeroReciboPago,
                    ventaCompleta.Fecha,
                    ventaCompleta.ClienteId,
                    ventaCompleta.Cliente?.Nombres ?? cliente.Nombres,
                    ventaCompleta.UsuarioId,
                    ventaCompleta.Usuario?.Nombres ?? usuario.Nombres,
                    ventaCompleta.Observaciones,
                    ventaCompleta.Total,
                    ventaCompleta.Detalles.Select(d => new DetalleVentaDto(
                        d.Id,
                        d.LibroId,
                        d.Libro?.Nombre ?? "N/A",
                        d.Lote,
                        d.Unidades,
                        d.ValorUnitario,
                        d.Subtotal
                    )).ToList()
                )
                : new VentaDto(
                    venta.Id,
                    venta.NumeroReciboPago,
                    venta.Fecha,
                    venta.ClienteId,
                    cliente.Nombres,
                    venta.UsuarioId,
                    usuario.Nombres,
                    venta.Observaciones,
                    venta.Total,
                    detallesVenta.Select(d => new DetalleVentaDto(
                        0,
                        d.LibroId,
                        "N/A",
                        d.Lote,
                        d.Unidades,
                        d.ValorUnitario,
                        d.Subtotal
                    )).ToList()
                );

            return ventaDto;
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<VentaDto?> GetByIdAsync(int id)
        {
            var venta = await _unitOfWork.Ventas.GetWithDetailsAsync(id);
            if (venta == null) return null;

            return new VentaDto(
                venta.Id,
                venta.NumeroReciboPago,
                venta.Fecha,
                venta.ClienteId,
                venta.Cliente?.Nombres ?? "N/A",
                venta.UsuarioId,
                venta.Usuario?.Nombres ?? "N/A",
                venta.Observaciones,
                venta.Total,
                venta.Detalles.Select(d => new DetalleVentaDto(
                    d.Id,
                    d.LibroId,
                    d.Libro?.Nombre ?? "N/A",
                    d.Lote,
                    d.Unidades,
                    d.ValorUnitario,
                    d.Subtotal
                )).ToList()
            );
        }

        public async Task<IEnumerable<VentaResumenDto>> SearchAsync(DateTime? desde, DateTime? hasta, string? clienteIdentificacion, int? libroId)
        {
            var ventas = await _unitOfWork.Ventas.SearchAsync(desde, hasta, clienteIdentificacion, libroId);

            return ventas.Select(v => new VentaResumenDto(
                v.Id,
                v.NumeroReciboPago,
                v.Fecha,
                v.Cliente?.Nombres ?? "N/A",
                v.Total
            ));
        }

        private byte[] GeneratePdf(Venta venta)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var pdfDocument = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header()
                        .AlignCenter()
                        .Text("RECIBO DE PAGO")
                        .FontSize(20)
                        .Bold()
                        .FontColor(Colors.Green.Darken2);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            column.Item()
                                .AlignCenter()
                                .Text("Centro de Idiomas - CECAR")
                                .FontSize(14)
                                .Bold();

                            column.Item()
                                .AlignCenter()
                                .Text("Corporación Universitaria del Caribe")
                                .FontSize(10);

                            column.Item().PaddingTop(15);

                            column.Item()
                                .Row(row =>
                                {
                                    row.RelativeItem().Text("Número de Recibo:").Bold();
                                    row.RelativeItem().AlignRight().Text(venta.NumeroReciboPago);
                                });

                            column.Item()
                                .Row(row =>
                                {
                                    row.RelativeItem().Text("Fecha:").Bold();
                                    row.RelativeItem().AlignRight().Text(venta.Fecha.ToString("dd/MM/yyyy HH:mm"));
                                });

                            column.Item().PaddingTop(10);

                            column.Item()
                                .Border(1)
                                .BorderColor(Colors.Grey.Medium)
                                .Padding(15)
                                .Column(clienteColumn =>
                                {
                                    clienteColumn.Spacing(5);

                                    clienteColumn.Item()
                                        .Text("INFORMACIÓN DEL CLIENTE")
                                        .Bold()
                                        .FontSize(13)
                                        .FontColor(Colors.Green.Darken2);

                                    clienteColumn.Item()
                                        .Row(row =>
                                        {
                                            row.RelativeItem()
                                                .Column(infoColumn =>
                                                {
                                                    infoColumn.Spacing(3);
                                                    infoColumn.Item()
                                                        .Text("Nombre Completo:")
                                                        .FontSize(9)
                                                        .FontColor(Colors.Grey.Darken1);
                                                    infoColumn.Item()
                                                        .Text(venta.Cliente?.Nombres ?? "N/A")
                                                        .Bold()
                                                        .FontSize(11);

                                                    infoColumn.Item()
                                                        .Text("Identificación:")
                                                        .FontSize(9)
                                                        .FontColor(Colors.Grey.Darken1);
                                                    infoColumn.Item()
                                                        .Text(venta.Cliente?.Identificacion ?? "N/A")
                                                        .Bold()
                                                        .FontSize(11);
                                                });

                                            row.RelativeItem()
                                                .Column(contactColumn =>
                                                {
                                                    contactColumn.Spacing(3);
                                                    if (!string.IsNullOrWhiteSpace(venta.Cliente?.Email))
                                                    {
                                                        contactColumn.Item()
                                                            .Text("Email:")
                                                            .FontSize(9)
                                                            .FontColor(Colors.Grey.Darken1);
                                                        contactColumn.Item()
                                                            .Text(venta.Cliente.Email)
                                                            .Bold()
                                                            .FontSize(11);
                                                    }

                                                    if (!string.IsNullOrWhiteSpace(venta.Cliente?.Celular))
                                                    {
                                                        contactColumn.Item()
                                                            .Text("Celular:")
                                                            .FontSize(9)
                                                            .FontColor(Colors.Grey.Darken1);
                                                        contactColumn.Item()
                                                            .Text(venta.Cliente.Celular)
                                                            .Bold()
                                                            .FontSize(11);
                                                    }
                                                });
                                        });
                                });

                            column.Item().PaddingTop(10);

                            column.Item()
                                .Text("DETALLES DE LA VENTA")
                                .Bold()
                                .FontSize(12);

                            column.Item()
                                .Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(3);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1.5f);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell().Element(CellStyle).Text("Libro").Bold();
                                        header.Cell().Element(CellStyle).AlignRight().Text("Lote").Bold();
                                        header.Cell().Element(CellStyle).AlignRight().Text("Cantidad").Bold();
                                        header.Cell().Element(CellStyle).AlignRight().Text("Precio Unit.").Bold();
                                        header.Cell().Element(CellStyle).AlignRight().Text("Subtotal").Bold();

                                        static IContainer CellStyle(IContainer container)
                                        {
                                            return container
                                                .BorderBottom(1)
                                                .BorderColor(Colors.Grey.Medium)
                                                .PaddingVertical(5)
                                                .PaddingHorizontal(5);
                                        }
                                    });

                                    foreach (var detalle in venta.Detalles)
                                    {
                                        table.Cell().Element(CellStyle).Text(detalle.Libro?.Nombre ?? "N/A");
                                        table.Cell().Element(CellStyle).AlignRight().Text(detalle.Lote);
                                        table.Cell().Element(CellStyle).AlignRight().Text(detalle.Unidades.ToString());
                                        table.Cell().Element(CellStyle).AlignRight().Text($"${detalle.ValorUnitario:N0}");
                                        table.Cell().Element(CellStyle).AlignRight().Text($"${detalle.Subtotal:N0}");

                                        static IContainer CellStyle(IContainer container)
                                        {
                                            return container
                                                .BorderBottom(1)
                                                .BorderColor(Colors.Grey.Lighten2)
                                                .PaddingVertical(5)
                                                .PaddingHorizontal(5);
                                        }
                                    }
                                });

                            column.Item().PaddingTop(10);

                            column.Item()
                                .AlignRight()
                                .Row(row =>
                                {
                                    row.ConstantItem(100).Text("TOTAL:").Bold().FontSize(14);
                                    row.ConstantItem(120).AlignRight().Text($"${venta.Total:N0}").Bold().FontSize(14);
                                });

                            
                            if (!string.IsNullOrWhiteSpace(venta.Observaciones))
                            {
                                column.Item().PaddingTop(15);
                                column.Item()
                                    .Background(Colors.Green.Lighten4)
                                    .Border(1)
                                    .BorderColor(Colors.Green.Lighten2)
                                    .Padding(12)
                                    .Column(obsColumn =>
                                    {
                                        obsColumn.Spacing(5);
                                        obsColumn.Item()
                                            .Text("Observaciones:")
                                            .Bold()
                                            .FontSize(11)
                                            .FontColor(Colors.Green.Darken2);
                                        obsColumn.Item()
                                            .Text(venta.Observaciones)
                                            .FontSize(10);
                                    });
                            }

                            column.Item().PaddingTop(15);
                            column.Item()
                                .Text($"Vendedor: {venta.Usuario?.Nombres ?? "N/A"}")
                                .FontSize(9)
                                .FontColor(Colors.Grey.Medium);
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text("Este es un documento generado automáticamente por SmartBook - CDI CECAR")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Medium);
                });
            });

            return pdfDocument.GeneratePdf();
        }
    }
}