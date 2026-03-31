using Microsoft.AspNetCore.Identity;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;
using System.Security.Cryptography;

namespace NexAuction.Infrastructure.Identity
{
    public class PasswordHasher : IPasswordHasher
    {
        private readonly AppDbContext context;
        public PasswordHasher(AppDbContext context)
        {
            this.context = context; 
        }

        private const int SaltSize = 16; //128 bit = 16 byte
        private const int HashSize = 32; //256 bit = 32 byte
        private const int Iteration = 100000;

        private readonly HashAlgorithmName algorithmName = HashAlgorithmName.SHA512;
        public (string Salt, string Hash) HashPassword(string passwordRegister)
        {
            byte[] Salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] Hash = Rfc2898DeriveBytes.Pbkdf2(passwordRegister, Salt, Iteration, algorithmName, HashSize); //hash + salt

            string FinalHash = Convert.ToBase64String(Hash);
            string FinalSalt = Convert.ToBase64String(Salt);

            return ( FinalSalt, FinalHash);

        }
        public bool VerifyPassword(string passwordLogin, string StoredSalt, string StoreHash)
        {
            byte[] originalhash = Convert.FromBase64String(StoreHash);
            byte[] originalsalt = Convert.FromBase64String(StoredSalt);

            byte[] loginhash = Rfc2898DeriveBytes.Pbkdf2(passwordLogin,originalsalt,Iteration,algorithmName, HashSize) ;

            return CryptographicOperations.FixedTimeEquals(loginhash, originalhash) ;

        }



    }
}
