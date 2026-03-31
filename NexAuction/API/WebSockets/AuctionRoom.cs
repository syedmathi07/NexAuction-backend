using System.Net.WebSockets;

namespace NexAuction.API.WebSockets
{
    public class AuctionRoom
    { //yeh track rakhega kis product ka timer chal raha he 
        public List<WebSocket> Sockets { get; set; } = new List<WebSocket>();// List ko yahan initialize karna lazmi hai takay ye null na ho
        public bool TimerStarted { get; set; } = false;
        public int Secoundleft { get; set; } = 120;
    }
}
