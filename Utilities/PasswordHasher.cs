using System;
using System.Security.Cryptography;
using System.Text;

namespace DoAnCoSo.Utilities
{
    public static class PasswordHasher
    {
        // Generate a salt for the password
        public static string GenerateSalt()
        {
            byte[] saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }
        
        // Hash a password with the provided salt
        public static string HashPassword(string password, string salt)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentNullException(nameof(password));
                
            if (string.IsNullOrEmpty(salt))
                throw new ArgumentNullException(nameof(salt));
                
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password + salt);
            
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(passwordBytes);
                return Convert.ToBase64String(hashBytes);
            }
        }
        
        // Verify a password against a stored hash and salt
        public static bool VerifyPassword(string password, string storedHash, string salt)
        {
            string computedHash = HashPassword(password, salt);
            return computedHash.Equals(storedHash);
        }
    }
} 