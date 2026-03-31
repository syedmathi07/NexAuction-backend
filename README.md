Phase 1: System Boot & Infrastructure Flow
Maqsad: Aik aisa "Basement" tayyar karna jo secure ho, fast ho, aur system ke har qadam ko record kare.
1. Configuration (Environment Variables)

Requirement: Sensitive data (DB Password, JWT Secret) ko code ya appsettings.json mein nahi rakhna tha takay leak na ho.


Achieved: Humne .env file banayi aur DotNetEnv library use ki. Program.cs mein builder.Configuration.AddEnvironmentVariables() use karke system ko bataya ke settings kahan se uthani hain.

2. Monitoring (In-Memory Logging)

Requirement: Baghair kisi external library (Serilog/File) ke RAM mein logs save karne thay.


Achieved: ILoggerProvider aur ILogger implement kiya. Aik static ConcurrentQueue<string> banayi jo thread-safe hai. Jab bhi app start hoti hai ya koi error aata hai, wo message RAM mein "Enqueue" ho jata hai. Admin endpoint se humne is RAM data ko access kiya.

3. Security & Control (Middleware Pipeline)

Requirement: API ko crash hone se bachana, unauthorized domains ko rokna, aur spammers ko handle karna.


Achieved:


Exception Middleware: Global try-catch lagaya jo har error ko pakar kar aik "Clean JSON" (Status 500) deta hai.


CORS: Policy lagayi jo sirf hamari frontend domain ko access deti hai.


Logging Middleware: Har request ka path aur processing time (milliseconds mein) record karta hai.


CSRF Middleware: "Double Submit Cookie" pattern use kiya (Cookie vs Header comparison).


Rate Limiting (Redis Based): Ye is phase ka sabse technical part tha. Humne Fixed Window (Login ke liye) aur Sliding Window Counter (Bidding ke liye) algorithm use kiya. Iska state Redis mein rakha (INCR aur EXPIRE commands ke sath) takay agar kal ko hum 10 servers bhi laga dein, toh user ki limit har jagah update ho.


Phase 2: User Authentication & Security Flow
Maqsad: User ki sahi pehchaan (Identity) karna aur usey uske ikhtiyaar (Roles) ke mutabiq jagah dena.
1. User Onboarding (Registration & Validation)

Requirement: Sirf sahi data save ho aur password kabhi bhi plain text mein na jaye.


Achieved:


FluentValidation: User ke input (Email, Password) ko controller mein aane se pehle hi validate kiya.


BCrypt: Password ko "Salt" ke sath hash kiya. DB mein agar koi hacker ghus bhi jaye, toh usey password kabhi nahi milega.

2. Authentication (Standard & Social Login)

Requirement: User ko login karwana aur uski "Identity" ka saboot (Token) dena.


Achieved:


JWT (Access Token): Short-lived token generate kiya jisme UserID aur Role (Admin/Buyer) ke "Claims" shamil hain.


Refresh Token Rotation: Aik long-lived token DB mein save kiya. Jab JWT expire hota hai, user refresh token de kar naya JWT leta hai, aur purana refresh token "Revoke" (khatam) ho jata hai.


OAuth (Google): Google Console se ClientID/Secret uthaye. User Google par authenticate hota hai, aur hamari API Google ke data ko use karke apna local JWT issue kar deti hai.

3. Authorization (RBAC)

Requirement: Admin aur Buyer ke darmiyan farq karna.


Achieved: Humne UsersRoles aur Roles table ke darmiyan LINQ Join query chalayi. Login ke waqt humne dekha ke user ka role kya hai aur usey JWT ke ClaimTypes.Role mein dala. Ab [Authorize(Roles = "Admin")] laga kar hum kisi bhi endpoint ko mehfooz kar sakte hain.


Phase 3: Product Discovery & Browsing
1. Browsing & Role-Based Access (Admin vs Buyer)

Requirement: Admin ko product par mukammal control (CRUD) dena tha, jabki Buyer sirf product search aur browse kar sakay.


How we achieved it:


Humne IProductService banayi jisme Admin ke liye Create/Update/Delete aur Buyer ke liye Get methods rakhe.


ProductController mein humne Phase 2 ka RBAC use kiya. Admin endpoints par [Authorize(Roles = "Admin")] lagaya aur Browsing endpoints par [Authorize(Roles = "Admin,Buyer")].


Benefit: Security ensure hui ke koi bhi aam user product ki price ya details change nahi kar sakta.


2. Pagination & Filtering (Offset Logic)

Requirement: Hazaaron products mein se sirf kaam ka data dikhana. Aik page par sirf 10 products hon aur category ke hisab se filter ho sakey.


How we achieved it:


Humne Offset Pagination use ki. Service layer mein Skip((page - 1) * 10) aur Take(10) ka formula lagaya.


Manual Join Logic: Kyunki aapne navigation properties use nahi ki thin, humne LINQ mein join p in context.products join c in context.categories use karke category name par filter lagaya.


Benefit: Database par load kam hua kyunki server poora data uthane ke bajaye sirf 10 records uthata hai.


3. In-Memory Caching (For Categories)

Requirement: Categories ka data database se bar bar uthane ke bajaye fast access karna (kyunki categories roz roz nahi badaltin).


How we achieved it:


Humne IMemoryCache implement kiya. Jab pehli baar categories mangi jati hain, wo DB se aati hain aur RAM mein save ho jati hain.


Agli har request par data seedha RAM se aata hai bina DB ko hit kiye.


Benefit: API ka response time "milliseconds" mein aa gaya aur Database connections bach gaye.


4. Detailed View via GraphQL (Bandwidth Optimization)

Requirement: Buyer ko "Detailed View" dena jisme wo sirf wahi fields mangay jo usey chahiye (Product Name + Highest Bidder) takay mobile data/bandwidth bach sakay.


How we achieved it:


Humne HotChocolate (GraphQL) setup kiya.


Aik Query class banayi jisme GetHighBidder method likha. Ismein humne manual join use karke Bids aur Users table se "Highest Amount" aur "Bidder Name" nikala.


Benefit: REST API ke bar-aks (where you get everything), GraphQL mein client ne sirf wahi fields mangi jo usey screen par dikhani thin. Is se network overhead khatam ho gaya.



Phase 4: The Live Auction (Real-Time)

Yahan Phase 4 ki complete summary hai ke hamari Requirements kya thin aur unhein humne Achieve kaise kiya:

1. Requirements aur Achievement Analysis
Requirement 1: Pure WebSocket Connection (No SignalR)

Achievement: Humne System.Net.WebSockets use karte huye aik custom WebSocketHandler banaya. app.Map("/ws/auction/{id}") ke zariye aik dedicated gateway banaya jahan buyers connect hote hain.


Logical Room Management: ConcurrentDictionary<Guid, AuctionRoom> use kiya gaya taake har product ke liye aik alag "kamra" (room) ho aur aik auction ka message doosri auction mein na jaye.

Requirement 2: Real-time Server-side Timer

Achievement: Jaise hi pehla buyer room join karta hai, server-side par aik async countdown timer (60s) shuru ho jata hai.


Broadcasting: Har second server saare connected users ko TIMER:X ka message bhejta hai. Yeh timer client-side par nahi balkay server-side (Source of truth) par chalta hai.

Requirement 3: Distributed High-Speed Bidding (Redis)

Achievement: Bidding logic ko fast karne ke liye humne "Redis-First" approach rakhi.


Flow: Jab user socket ke zariye bid bhejta hai, toh system DB check karne ke bajaye Redis se StringGetAsync karke current highest bid uthata hai. Agar bid valid hai, tabhi DB mein save kiya jata hai, warna socket par foran error bhej diya jata hai.

Requirement 4: Automated Auction Closing (Signals)

Achievement: Jaise hi timer 0 hota hai, WebSocketHandler khud Status = "closed" update karta hai.


DB Trigger: Database mein laga hua Postgres Trigger foran detect karta hai ke status closed ho gaya hai aur OutboxEvents table mein aik "Signal" generate kar deta hai (Jo Phase 5 ke liye base bana).


2. The Great Shift: BidController se WebSocketHandler tak
Aapne is phase mein aik bohat barri architectural tabdeeli (change) ki hai. Iska comparison niche diya gaya hai:
Feature	Old Way (BidController)	New Way (Pure WebSocket)
Connection	Har bid par naya HTTP request banta tha.	Aik hi persistent connection par sab hota hai.
Latency	HTTP Headers aur Handshake ki wajah se slow tha.	Bohat fast (Low overhead) kyunki connection pehle se khula hai.
Authentication	[Authorize] attribute automatic kaam karta tha.	Humne Query String se token nikal kar Manual Validation ki.
State	Server ko nahi pata hota tha user online hai ya nahi.	Server ko exact pata hai room mein kitne log active hain.
Logic Location	Controller logic handle karta tha.	WebSocketHandler ab Controller aur Service dono ka kaam kar raha hai.
Kyun kiya yeh change?
Auction mein seconds ki ahmiyat hoti hai. HTTP requests mein delay (latency) aa sakta hai jis se user ki bid miss ho sakti hai. WebSocket mein message milte hi miliseconds mein processing ho jati hai, jo aik professional bidding site ki requirement hai.

3. Security aur Hardening (Manual Auth & CSRF)

Auth Requirement: Kyunki ab [Authorize] attribute available nahi tha, humne JwtSecurityTokenHandler use karke token ko manually validate kiya. Bina valid JWT ke koi bhi room join nahi kar sakta.


CSRF Protection: WebSocket handshake ke waqt hum token verify karte hain. Aik baar connection ban jaye, toh wo "Trusted" ho jata hai aur us session mein CSRF ka khatra khatam ho jata hai kyunki browser scripts WebSocket ke andar messages inject nahi kar saktin.


Rate Limiting: Humne Redis-based limiting ko barkarar rakha takay koi bot socket ke andar hazaaron messages na bhej sakay.


4. Phase 4 ka Directory & Logic Structure (Final Look)

NexAuction.API/WebSockets/:


WebSocketHandler.cs: Pura control room (Auth, Timer, Logic).


AuctionRoom.cs: Har room ki state (Sockets, Timer flag).


NexAuction.Core/DTOs/:


WebSocketBidMessage.cs: JSON format jo user socket par bhejta hai.


NexAuction.Infrastructure/Persistence/:


Triggers/: Postgres SQL scripts jo Status change par Outbox mein data dalti hain.













Phase 5: Auction End \& Event-Driven Signals

1. The Trigger Event (Timer to DB)

Requirement: Jaise hi real-time timer 0 par pahunche, system ko pata chalna chahiye ke auction khatam ho gayi hai aur results freeze ho jane chahiye.


How we achieved it:


Humne WebSocketHandler ke StartAuctionTimer method mein condition lagayi ke jab i == 0 ho jaye, toh code automatically Database mein Auctions table ka status "closed" kar de.


Humein ID management ka masla tha, toh humne C# mein hi Guid.NewGuid() generate kiya aur usey LastEventId mein save kiya takay DB Trigger ko wahi ID mil sakay.

2. DB Trigger Signal (The Bridge)

Requirement: Application layer (C#) aur Database layer ke darmiyan aik mazboot talluq banana tha bina MediatR use kiye.


How we achieved it:


Humne PostgreSQL mein aik Trigger banaya jo sirf tab fire hota hai jab Status column "closed" hota hai.


Is trigger ne automatically OutboxEvents table mein aik entry daal di. Isse ye faida hua ke agar hamari API crash bhi ho jaye, toh Database ke paas record mojood hai ke ye auction khatam ho chuki hai aur iska signal dena baaki hai.

3. Background Services (The Workers)
Aapne Background Services ke baare mein pucha, ye is phase ka sabse ahem hissa hain. Humne do (2) tarah ki background services use ki:
A. OutboxPollerWorker (The Dispatcher):

Role: Ye aik BackgroundService hai jo har 5 second baad khamoshi se database check karti hai.


Logic: Ye dekhti hai ke OutboxEvents table mein koi aisa record hai jo IsProcessed = true hai (jo trigger ne dala tha)?


Action: Jaise hi ise record milta hai, ye DB se Winner ki details (Highest Bidder) nikalta hai aur aik message RabbitMQ par phenk deta hai. Phir ye DB se us record ko delete/update kar deta hai takay kaam dobara na ho.

B. AuctionEventConsumer (The Listener):

Role: Ye service RabbitMQ ke queues ke upar "Kaan laga kar" (Listen) baithi rehti hai.


Logic: Iska API ke database se koi lena dena nahi hai. Ye sirf RabbitMQ se messages receive karti hai.


Action: Jaise hi RabbitMQ se AuctionFinalized ka message aata hai, ye foran do kaam karti hai:


Invoice Generation: Console par print karti hai ke PDF ban gayi hai.


Notification: Winner ko email bhejti hai.

4. RabbitMQ (The Message Broker)

Requirement: Aik event se multiple kaam karwana (Invoice + Email) baghair main API ko slow kiye.


How we achieved it:


Humne Fanout Exchange use kiya. Iska faida ye hai ke humne message sirf "Exchange" ko diya, aur RabbitMQ ne khud uski copies bana kar invoice_queue aur notification_queue dono mein daal dein.


Achievement: Isse "Decoupling" achieve hui. Agar kal ko humein "Shipping Service" bhi add karni ho, toh humein purana code nahi cherhna parega, sirf RabbitMQ mein aik nayi queue add karni hogi.




