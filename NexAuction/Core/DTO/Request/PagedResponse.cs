namespace NexAuction.Core.DTO.Request
{
    public class PagedResponse<T>
    {

        public IEnumerable<T> Data { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalRecords { get; set; }


    }
}
