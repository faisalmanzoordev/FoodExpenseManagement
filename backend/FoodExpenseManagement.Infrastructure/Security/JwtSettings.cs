using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Security
{
    public sealed class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string SigningKey { get; set; } = string.Empty;
        public int AccessTokenMinutes { get; set; } = 15;

        public byte[] GetSigningKeyBytes()
        {
            byte[] keyBytes;

            try
            {
                keyBytes = Convert.FromBase64String(SigningKey);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must be a Base64-encoded value.",
                    exception);
            }

            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must decode to at least 32 bytes.");
            }

            return keyBytes;
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Issuer))
            {
                throw new InvalidOperationException("Jwt:Issuer is required.");
            }

            if (string.IsNullOrWhiteSpace(Audience))
            {
                throw new InvalidOperationException("Jwt:Audience is required.");
            }

            if (AccessTokenMinutes < 1 || AccessTokenMinutes > 1440)
            {
                throw new InvalidOperationException(
                    "Jwt:AccessTokenMinutes must be between 1 and 1440.");
            }

            _ = GetSigningKeyBytes();
        }
    }
}
