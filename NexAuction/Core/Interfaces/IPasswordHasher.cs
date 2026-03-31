namespace NexAuction.Core.Interfaces
{
    public interface IPasswordHasher
    {
        (string Salt, string Hash) HashPassword(string passwordRegister);  //register ke time use hoga 
        bool VerifyPassword(string passwordLogin, string StoredSalt, string StoreHash); //login ke time chech hoga 
    }
}
