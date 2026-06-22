var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSingleton<HitecUniPortal.Services.DatabaseService>();

// 1. Tell the app to use Cookie Authentication
builder.Services.AddAuthentication("MyCookieAuth").AddCookie("MyCookieAuth", options =>
{
    options.Cookie.Name = "HitecUniPortalCookie";
    options.LoginPath = "/Index"; // If they aren't logged in, send them back to the login page
});

// 2. THE FIX IS HERE: It should be .Build(), not .CreateBuilder()
var app = builder.Build();

// Configure the HTTP request pipeline.
// Configure the HTTP request pipeline.
// if (!app.Environment.IsDevelopment())
// {
//     app.UseExceptionHandler("/Error");
//     app.UseHsts();
// }
app.UseDeveloperExceptionPage();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 3. Enable Authentication (Must be before Authorization!)
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();