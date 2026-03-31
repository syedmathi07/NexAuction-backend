namespace NexAuction.API.Middleware
{
    public class CSRFMiddleware
    {
        /* 
         CSRF tab khatarnaak hota hai jab hum Cookies ya Social Login (Google) use karte hain. 
        Ye middleware check karega ke "State-changing" requests (POST, PUT, DELETE) mein ek khas security header mojood hai ya nahi.
         */
        private readonly RequestDelegate requestDelegate;
        private readonly ILogger<CSRFMiddleware> logger;

        public CSRFMiddleware(RequestDelegate requestDelegate, ILogger<CSRFMiddleware> logger)
        {
            this.requestDelegate = requestDelegate;
            this.logger = logger;
        }
        public async Task Invoke(HttpContext context)
        {
            var method = context.Request.Method;

            // Sirf un methods ko check karein jo data change karte hain
            if (method == "POST" || method == "PUT" || method == "DELETE")
            {
                // Check karein ke request mein 'X-XSRF-TOKEN' header hai ya nahi
                // Note: Frontend ko ye header bhejna parega (e.g., Axios/Fetch mein)
                if (!context.Request.Headers.ContainsKey("X-XSRF-TOKEN"))
                {
                    logger.LogWarning($"CSRF Attack Blocked: Missing Header in {method} {context.Request.Path}");

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new { Message = "CSRF Token missing or invalid." });
                    return;
                }
            }

            await requestDelegate(context);
        }
    }
}
/* 
 
Aapne bilkul sahi point pakra hai! CSRF protection "Double Submit Cookie" pattern par kaam karti hai. Agar server token generate karke client ko nahi bhejega, toh client wapis kya bhejega?
JWT authentication mein CSRF tab zaroori hota hai agar aap tokens ko Cookies mein store kar rahe hon. Agar aap LocalStorage use kar rahe hain toh CSRF ka khatra kam hota hai, lekin "Best Practices" ke mutabiq ise seekhna bohat zaroori hai.
Isko implement karne ka sahi tareeka ye hai:
CSRF Flow (Double Submit Cookie Pattern)
Server side: Login ke waqt ya har request par server ek random string (CSRF Token) banata hai aur usey ek Cookie mein rakh kar bhejta hai.
Client side: Frontend (React/Vue) us cookie ko read karta hai aur har "Data-changing" request (POST/PUT) ke Header mein wahi token dal kar bhejta hai.
Middleware: Aapka middleware check karta hai ke Cookie wala token aur Header wala token aapas mein match kar rahe hain ya nahi.
Step 1: CSRF Token Generate Karna
Humein ek aisa rasta chahiye jahan se user ko pehla token mile. Behtar ye hai ke hum ise Login ke waqt bhejein.
AuthController.cs mein tabdeeli:
code
C#
[HttpPost("Login")]
public async Task<ActionResult> LoginUser(LoginDTO loginDTO)
{
    // ... aapka purana login logic ...
    var response = await tokenService.LoginAsync(userWithRole.User, userWithRole.Rolename);

    // --- CSRF TOKEN GENERATION ---
    var csrfToken = Guid.NewGuid().ToString(); // Ek random string
    
    // Isay Cookie mein set karein (Frontend isay read kar sakay ga)
    Response.Cookies.Append("XSRF-TOKEN", csrfToken, new CookieOptions {
        HttpOnly = false, // Zaroori hai takay frontend JS isay read kar sakay
        Secure = true,    // Sirf HTTPS par kaam karega
        SameSite = SameSiteMode.Lax
    });

    return Ok(response);
}
Step 2: CsrfMiddleware.cs ko Update Karein (Validation)
Ab middleware sirf header check nahi karega, balkay Header ko Cookie ke saath compare karega.
code
C#
public async Task InvokeAsync(HttpContext context)
{
    var method = context.Request.Method;

    // Sirf POST, PUT, DELETE par check karein
    if (method == "POST" || method == "PUT" || method == "DELETE")
    {
        // 1. Header se token uthaen
        var headerToken = context.Request.Headers["X-XSRF-TOKEN"].ToString();
        
        // 2. Cookie se token uthaen
        var cookieToken = context.Request.Cookies["XSRF-TOKEN"];

        // 3. Compare karein
        if (string.IsNullOrEmpty(headerToken) || headerToken != cookieToken)
        {
            _logger.LogWarning($"CSRF Violation: Header '{headerToken}' does not match Cookie '{cookieToken}'");
            
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { Message = "Invalid CSRF Token." });
            return;
        }
    }

    await _next(context);
}
Step 3: Global Filter (Optional but Professional)
Agar aap chahte hain ke ye token har request par "Refresh" hota rahe, toh aap Program.cs mein ek chota sa middleware add kar sakte hain jo har response ke saath naya cookie bheje:
Program.cs
code
C#
app.Use((context, next) => 
{
    // Har response mein ek naya CSRF token bhej dein takay wo expire na ho
    var token = Guid.NewGuid().ToString();
    context.Response.Cookies.Append("XSRF-TOKEN", token, new CookieOptions { HttpOnly = false });
    return next();
});
Summary (Frontend future ke liye):
Jab aap future mein frontend banayenge (React etc.), toh aapka code kuch aisa hoga:
Browser login ke baad automatic Cookie (XSRF-TOKEN) save kar lega.
Aap apne Frontend code (Axios) mein ye likhenge:
code
JavaScript
// Cookie se token uthao
const csrfToken = document.cookie.replace(/(?:(?:^|.*;\s*)XSRF-TOKEN\s*\=\s*([^;]*).*$)|^.*$/, "$1");

// Har request ke header mein dalo
axios.post('/api/products', data, {
    headers: { 'X-XSRF-TOKEN': csrfToken }
});
 
 
 */