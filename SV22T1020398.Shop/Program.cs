using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
// ĐỔI "DefaultConnection" THÀNH "LiteCommerceDB" ĐỂ ĐÚNG VỚI FILE JSON CỦA BẠN
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB") ?? "";
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        // Khi ai đó chưa đăng nhập mà cố tình vào trang bị khóa...
        // ...hệ thống sẽ tự động đá họ về trang này:
        options.LoginPath = "/Account/Login";

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });
// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {

        options.LoginPath = "/Account/Login"; // Đường dẫn đến trang login nếu chưa đăng nhập
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7); // Thời gian sống của cookie
    });
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Giỏ hàng tồn tại trong 30 phút kể từ khi ngừng tương tác
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();
app.UseAuthentication(); // Bật tính năng xác thực
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
