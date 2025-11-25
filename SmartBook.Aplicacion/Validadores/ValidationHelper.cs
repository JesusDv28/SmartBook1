using System.Text.RegularExpressions;

namespace SmartBook.Aplicacion.Validadores
{
    public static class ValidationHelper
    {
        
        public static bool IsValidColombianPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            var cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");

           
            if (cleanPhone.Length != 10)
                return false;

            
            if (!cleanPhone.All(char.IsDigit))
                return false;

            if (cleanPhone[0] != '3')
                return false;

            return true;
        }

 
        public static bool IsValidColombianId(string identificacion)
        {
            if (string.IsNullOrWhiteSpace(identificacion))
                return false;

            var cleanId = Regex.Replace(identificacion, @"[\s\-\.]", "");

            if (cleanId.Length < 6 || cleanId.Length > 10)
                return false;

         
            if (!cleanId.All(char.IsDigit))
                return false;

            if (cleanId.All(c => c == '0'))
                return false;

            return true;
        }

        
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email && email.Length <= 100;
            }
            catch
            {
                return false;
            }
        }

        
        public static bool IsValidInstitutionalEmail(string email)
        {
            if (!IsValidEmail(email))
                return false;

            return email.Contains("@cecar.edu.co", StringComparison.OrdinalIgnoreCase) ||
                   email.Contains("@cecar", StringComparison.OrdinalIgnoreCase);
        }

      
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var pattern = @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s\-'\.]+$";
            return Regex.IsMatch(name, pattern) && name.Trim().Length >= 2 && name.Trim().Length <= 200;
        }


        public static bool IsValidPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            if (password.Length < 8)
                return false;

            
            if (!password.Any(char.IsUpper))
                return false;

            if (!password.Any(char.IsLower))
                return false;

            if (!password.Any(char.IsDigit))
                return false;

            var specialChars = @"!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?";
            if (!password.Any(c => specialChars.Contains(c)))
                return false;

            return true;
        }

        public static bool IsValidBirthDate(DateTime fechaNacimiento)
        {
            if (fechaNacimiento > DateTime.Now)
                return false;

            if (fechaNacimiento.Year < 1900)
                return false;

            return true;
        }

        public static int CalculateAge(DateTime fechaNacimiento)
        {
            var today = DateTime.Today;
            var age = today.Year - fechaNacimiento.Year;
            if (fechaNacimiento.Date > today.AddYears(-age))
                age--;
            return age;
        }

        public static string CleanPhoneNumber(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return string.Empty;

            return Regex.Replace(phone, @"[\s\-\(\)]", "");
        }

        public static string CleanIdentification(string identificacion)
        {
            if (string.IsNullOrWhiteSpace(identificacion))
                return string.Empty;

            return Regex.Replace(identificacion, @"[\s\-\.]", "");
        }
    }
}