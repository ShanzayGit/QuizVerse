using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuizVerse.Data;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Reposotories;
using QuizVerse.Services;
using QuizVerse.Hubs;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;

    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<AppClaimsFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
}); builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddMemoryCache();
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.AddSingleton<DapperContext>();
builder.Services.AddScoped<IQuizRepository, QuizRepository>();
builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
builder.Services.AddScoped<IAttemptRepository, AttemptRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSignalR();
builder.Services.AddScoped<IContactEmailService, NoEmailService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("contact", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanManageQuizzes", policy =>
        policy.RequireClaim(AppClaims.Permission, AppClaims.ManageQuizzes));

    options.AddPolicy("CanTakeQuizzes", policy =>
        policy.RequireClaim(AppClaims.Permission, AppClaims.TakeQuizzes));
});

// Re-read each user's claims from the database every 30 seconds instead of every 30 minutes,
// so a block or a changed permission takes effect quickly.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromSeconds(1800));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    
    foreach (var role in new[] { "Admin", "User" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }
    async Task EnsureClaimAsync(ApplicationUser user, string type, string value)
    {
        var existing = await userManager.GetClaimsAsync(user);
        if (!existing.Any(c => c.Type == type && c.Value == value))
            await userManager.AddClaimAsync(user, new Claim(type, value));
    }
    var adminEmail = "admin@quizverse.com";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "Admin",
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(admin, "ADm1n@2D");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
if (adminUser != null)
    await EnsureClaimAsync(adminUser, AppClaims.Permission, AppClaims.ManageQuizzes);

// give every existing normal user the permission to take quizzes
foreach (var u in await userManager.GetUsersInRoleAsync("User"))
    await EnsureClaimAsync(u, AppClaims.Permission, AppClaims.TakeQuizzes);
    static Question Q(string text, string correct, params string[] wrong) => new()
    {
        Text = text,
        Option = wrong.Select(w => new AnswerOption { text = w })
            .Append(new AnswerOption { text = correct, IsCorrect = true })
            .OrderBy(_ => Guid.NewGuid())
            .ToList()
    };

    if (!db.Quizzes.Any())
    {
        db.Quizzes.AddRange(
            new Quiz
            {
                Title = "C# Basics",
                Description = "Test your knowledge of C# fundamentals.",
                TimeLimitMinutes = 10,
                IsPublished = true,
                Questions = new List<Question>
                {
                Q("Which keyword creates a new object?", "new", "make", "create", "alloc"),
                Q("Which type stores true or false?", "bool", "int", "string", "char"),
                Q("Which loop always runs at least once?", "do-while", "for", "foreach", "while")
                }
            },
            new Quiz
            {
                Title = "HTML Quiz",
                Description = "Check your HTML skills.",
                TimeLimitMinutes = 10,
                IsPublished = true,
                Questions = new List<Question>
                {
                Q("Which tag creates a hyperlink?", "<a>", "<link>", "<href>", "<url>"),
                Q("Which tag is the largest heading?", "<h1>", "<h6>", "<head>", "<title>")
                }
            },
            new Quiz
            {
                Title = "SQL Intro",
                Description = "Basic queries and filtering.",
                TimeLimitMinutes = 10,
                IsPublished = false,
                Questions = new List<Question>
                {
                Q("Which keyword reads rows from a table?", "SELECT", "GET", "FETCH", "OPEN"),
                Q("Which clause filters rows?", "WHERE", "ORDER BY", "GROUP BY", "JOIN")
                }
            });
        db.SaveChanges();
    }
}

var pipelineLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Pipeline");
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();

    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Response-Time-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        return Task.CompletedTask;
    });

    await next();   // everything after this line runs on the way back out

    stopwatch.Stop();

    var path = context.Request.Path;
    var isFile = path.StartsWithSegments("/lib") || path.StartsWithSegments("/css") || path.StartsWithSegments("/js");
    if (isFile) return;

    var user = context.User;
    var who = user.Identity?.IsAuthenticated == true
        ? $"{user.FindFirst("FullName")?.Value ?? user.Identity.Name} ({(user.IsInRole("Admin") ? "Admin" : "User")})"
        : "anonymous";

    // the path only: the query string can hold password-reset tokens
    pipelineLogger.LogInformation("{Method} {Path} -> {Status} in {Ms} ms by {Who}",
        context.Request.Method, path.Value, context.Response.StatusCode, stopwatch.ElapsedMilliseconds, who);
});

// 3) INLINE BRANCH: a tiny health check. Map starts a branch and Run ends it, so nothing after it runs.
app.Map("/health", branch => branch.Run(async context =>
{
    context.Response.ContentType = "text/plain";
    await context.Response.WriteAsync("QuizVerse is running");
}));

app.UseRouting();
app.UseRateLimiter();
app.UseSession();
app.UseAuthentication();
//app.Use(async (context, next) =>
//{
//    var user = context.User;

//    if (user.Identity?.IsAuthenticated == true &&
//        !context.Request.Path.StartsWithSegments("/Account"))
//    {
//        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
//        context.Response.Redirect("/Account/Login?blocked=true");
//        return;   // short-circuit: next() is not called, so the request stops here
//    }

//    await next();
//});
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
