namespace NexAuction.Core.DTO.Request
{
    public class LoginDTO
    {
        public string Email {  get; set; }
        public string Passwordlogin { get; set; }
        //public string LoginAccessToken { get; set; }
        //public string  LoginReferestoken { get; set; }

        public string LoginRole {  get; set; }
        //public Guid UID { get; set; }
    }
}
