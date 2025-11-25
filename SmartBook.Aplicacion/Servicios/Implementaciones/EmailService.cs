using System.Net.Http;
using System.Text;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SmartBook.Aplicacion.Options;
using SmartBook.Aplicacion.Servicios.Interfaces;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class EmailService : IEmailService
    {
        private readonly EmailOptions _options;
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUser;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;
        private readonly string _logoUrl;

        public EmailService(IOptions<EmailOptions> options)
        {
            _options = options.Value;
            _smtpHost = _options.Host ?? throw new InvalidOperationException("Email SMTP Host not configured");
            _smtpPort = _options.Port;
            _smtpUser = _options.User ?? throw new InvalidOperationException("Email SMTP User not configured");
            _smtpPassword = _options.Password ?? throw new InvalidOperationException("Email SMTP Password not configured");
            _fromEmail = _options.FromEmail ?? throw new InvalidOperationException("Email From Email not configured");
            _fromName = _options.FromName ?? "SmartBook - CDI CECAR";
           
            _logoUrl = _options.LogoUrl ?? "https://repositorio.cecar.edu.co/assets/custom/images/logo.png";
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_fromName, _fromEmail));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = body
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_smtpHost, _smtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_smtpUser, _smtpPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        public async Task SendEmailConfirmationAsync(string to, string token, string baseUrl)
        {
            var confirmUrl = $"{baseUrl}/api/usuarios/confirmar-email?token={Uri.EscapeDataString(token)}";
            var body = GetEmailTemplate(
                "Confirmación de Correo Electrónico",
                $"<p>Estimado usuario,</p><p>Gracias por registrarse en SmartBook - Centro de Idiomas CECAR.</p><p>Para completar el proceso de registro y activar su cuenta, por favor haga clic en el siguiente enlace:</p><p style='text-align: center; margin: 30px 0;'><a href='{confirmUrl}' style='background-color: #4caf50; color: white; padding: 15px 30px; text-decoration: none; border-radius: 5px; display: inline-block; font-weight: bold; box-shadow: 0 2px 5px rgba(0,0,0,0.2);'>Confirmar Correo Electrónico</a></p><p><strong>Este enlace expirará en 1 hora.</strong></p><p>Si no puede hacer clic en el enlace, copie y pegue la siguiente URL en su navegador:</p><p style='background-color: #f0f0f0; padding: 10px; border-radius: 5px; word-break: break-all; font-family: monospace; font-size: 12px;'>{confirmUrl}</p><p>Si no solicitó esta confirmación, puede ignorar este correo de forma segura.</p>"
            );

            await SendEmailAsync(to, "Confirmación de Correo Electrónico - SmartBook", body);
        }

        public async Task SendAccountCreatedConfirmationAsync(string to, string nombres)
        {
            var body = GetEmailTemplate(
                "Cuenta Creada Exitosamente",
                $"<p>Estimado/a {nombres},</p><p>¡Bienvenido/a a SmartBook!</p><p>Su correo electrónico ha sido confirmado exitosamente y su cuenta ha sido activada en el sistema SmartBook del Centro de Idiomas CECAR.</p><p><strong>Ya puede iniciar sesión y comenzar a utilizar el sistema.</strong></p><p>Si tiene alguna pregunta o necesita asistencia, no dude en contactarnos.</p><p>Gracias por formar parte de nuestra comunidad.</p><p style='margin-top: 30px;'><strong>Equipo SmartBook - CDI CECAR</strong></p>"
            );

            await SendEmailAsync(to, "Cuenta Creada Exitosamente - SmartBook", body);
        }

        public async Task SendPasswordResetAsync(string to, string token, string baseUrl)
        {
            var resetUrl = $"{baseUrl}/api/usuarios/confirmar-reset-password";
            var body = GetEmailTemplate(
                "Restablecimiento de Contraseña",
                $"<p>Estimado usuario,</p><p>Ha solicitado restablecer su contraseña en el sistema SmartBook.</p><p><strong>Token de restablecimiento:</strong></p><p style='background-color: #f0f0f0; padding: 15px; border-radius: 5px; font-family: monospace; word-break: break-all;'>{token}</p><p>Para restablecer su contraseña, use el siguiente endpoint:</p><p><strong>POST</strong> {resetUrl}</p><p><strong>Body (JSON):</strong></p><pre style='background-color: #f0f0f0; padding: 10px; border-radius: 5px;'>{{\"token\": \"{token}\", \"nuevaContrasena\": \"SuNuevaContrasena123!\"}}</pre><p><strong>Este token expirará en 1 hora.</strong></p><p>Si no solicitó este restablecimiento, puede ignorar este correo de forma segura.</p>"
            );

            await SendEmailAsync(to, "Restablecimiento de Contraseña - SmartBook", body);
        }

        public async Task SendPasswordResetConfirmationAsync(string to, string nombres)
        {
            var body = GetEmailTemplate(
                "Contraseña Restablecida Exitosamente",
                $"<p>Estimado/a {nombres},</p><p><strong>Su contraseña ha sido restablecida exitosamente.</strong></p><p>Ya puede iniciar sesión en el sistema SmartBook con su nueva contraseña.</p><p><strong>Importante:</strong> Si usted no realizó esta acción, por favor contacte al administrador del sistema inmediatamente a través de: cdi@cecar.edu.co</p><p>Por su seguridad, le recomendamos:</p><ul><li>Usar una contraseña segura y única</li><li>No compartir su contraseña con nadie</li><li>Cambiar su contraseña periódicamente</li></ul>"
            );

            await SendEmailAsync(to, "Contraseña Restablecida - SmartBook", body);
        }

        public async Task SendVentaNotificationAsync(string to, string nombres, byte[] pdfContent, string numeroRecibo)
        {
            var body = GetEmailTemplate(
                "Confirmación de Compra - SmartBook",
                $@"
                    <div style='margin-bottom: 25px;'>
                        <p style='font-size: 16px; margin-bottom: 15px;'>Estimado/a <strong>{nombres}</strong>,</p>
                        <p style='font-size: 15px; line-height: 1.8; color: #555;'>Gracias por su compra en el Centro de Idiomas CECAR. Su transacción ha sido procesada exitosamente.</p>
                    </div>
                    
                    <div style='background-color: #e8f5e9; border-left: 4px solid #4caf50; padding: 20px; margin: 25px 0; border-radius: 5px;'>
                        <h3 style='color: #2e7d32; margin-top: 0; margin-bottom: 10px; font-size: 18px;'>
                            📄 Detalle de su Compra
                        </h3>
                        <p style='margin: 5px 0; font-size: 14px; color: #555;'>
                            <strong>Número de Recibo:</strong> <span style='color: #2e7d32; font-weight: bold; font-size: 16px;'>{numeroRecibo}</span>
                        </p>
                        <p style='margin: 15px 0 5px 0; font-size: 14px; color: #555;'>
                            Adjunto encontrará el recibo de pago en formato PDF con todos los detalles de su transacción.
                        </p>
                    </div>
                    
                    <div style='background-color: #f1f8f4; padding: 20px; margin: 25px 0; border-radius: 5px; border: 1px solid #c8e6c9;'>
                        <h3 style='color: #2e7d32; margin-top: 0; margin-bottom: 15px; font-size: 16px;'>
                            ℹ️ Información Importante
                        </h3>
                        <ul style='margin: 0; padding-left: 20px; color: #555; line-height: 1.8;'>
                            <li style='margin-bottom: 8px;'>Conserve este correo como comprobante de su compra</li>
                            <li style='margin-bottom: 8px;'>El recibo PDF contiene toda la información detallada de su transacción</li>
                            <li style='margin-bottom: 8px;'>Si tiene alguna pregunta, no dude en contactarnos</li>
                        </ul>
                    </div>
                    
                    <div style='margin-top: 30px; padding-top: 20px; border-top: 2px solid #e0e0e0;'>
                        <p style='color: #666; font-size: 14px; margin-bottom: 5px;'>Atentamente,</p>
                        <p style='color: #2e7d32; font-weight: bold; font-size: 15px; margin: 0;'>Equipo SmartBook - Centro de Idiomas CECAR</p>
                    </div>"
            );

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_fromName, _fromEmail));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = $"Confirmación de Compra - Recibo N° {numeroRecibo}";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = body
            };

            bool logoIncrustado = false;
            
            var logoUrls = new List<string>
            {
                _logoUrl,
                "https://repositorio.cecar.edu.co/assets/custom/images/logo.png",
                "https://www.cecar.edu.co/wp-content/uploads/logo-cecar.png",
                "https://credito.cecar.edu.co/assets/logo/logo.png"
            };

            
            foreach (var logoUrl in logoUrls.Distinct())
            {
                try
                {
                    using var httpClient = new HttpClient();
                    httpClient.Timeout = TimeSpan.FromSeconds(10);
                    httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    
                    var logoBytes = await httpClient.GetByteArrayAsync(logoUrl).ConfigureAwait(false);

                    if (logoBytes != null && logoBytes.Length > 0)
                    {
                      
                        var contentType = "image/png";
                        if (logoUrl.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || 
                            logoUrl.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                        {
                            contentType = "image/jpeg";
                        }

                        var logo = bodyBuilder.LinkedResources.Add("logo.png", logoBytes, ContentType.Parse(contentType));
                        logo.ContentId = "cecar-logo";
                        logo.ContentDisposition = new ContentDisposition(ContentDisposition.Inline);
                        logoIncrustado = true;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error al descargar logo desde {logoUrl}: {ex.Message}");
                }
            }

            if (!logoIncrustado)
            {
                var fallbackUrl = logoUrls.FirstOrDefault() ?? "https://repositorio.cecar.edu.co/assets/custom/images/logo.png";
                body = body.Replace("cid:cecar-logo", fallbackUrl);
                bodyBuilder.HtmlBody = body;
            }

            bodyBuilder.Attachments.Add($"Recibo_{numeroRecibo}.pdf", pdfContent, ContentType.Parse("application/pdf"));
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_smtpHost, _smtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_smtpUser, _smtpPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        private string GetEmailTemplate(string title, string content)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <style>
        body {{ 
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; 
            line-height: 1.6; 
            color: #333; 
            margin: 0; 
            padding: 0; 
            background-color: #f5f5f5;
        }}
        .container {{ 
            max-width: 600px; 
            margin: 30px auto; 
            background-color: #ffffff;
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
            border-radius: 8px;
            overflow: hidden;
        }}
        .header {{ 
            background: linear-gradient(135deg, #2e7d32 0%, #4caf50 100%);
            color: white; 
            padding: 30px 20px; 
            text-align: center; 
        }}
        .header h1 {{
            margin: 15px 0 0 0;
            font-size: 24px;
            font-weight: 600;
            text-shadow: 0 2px 4px rgba(0,0,0,0.2);
        }}
        .content {{ 
            background-color: #ffffff; 
            padding: 35px 30px; 
        }}
        .footer {{ 
            text-align: center; 
            padding: 25px 20px; 
            background-color: #f9f9f9;
            color: #666; 
            font-size: 12px; 
            border-top: 1px solid #e0e0e0;
        }}
        .logo {{ 
            max-width: 180px; 
            height: auto; 
            display: block; 
            margin: 0 auto 15px auto;
            background-color: white;
            padding: 10px;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(0,0,0,0.1);
        }}
        @media only screen and (max-width: 600px) {{
            .container {{
                margin: 0;
                border-radius: 0;
            }}
            .content {{
                padding: 25px 20px;
            }}
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <img src='cid:cecar-logo' alt='CECAR Logo' class='logo' onerror='this.style.display=\\'none\\';' />
            <h1>{title}</h1>
        </div>
        <div class='content'>
            {content}
        </div>
        <div class='footer'>
            <p style='margin: 5px 0;'><strong>Centro de Idiomas - Corporación Universitaria del Caribe (CECAR)</strong></p>
            <p style='margin: 5px 0; color: #4caf50;'>SmartBook - Sistema de Gestión de Inventario</p>
            <p style='margin: 10px 0 0 0; font-size: 11px; color: #999;'>Este es un correo automático, por favor no responda a este mensaje.</p>
        </div>
    </div>
</body>
</html>";
        }
    }
}
