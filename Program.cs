using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Localization;
using System.Globalization;

var isPublishedExecutable =
    string.Equals(Path.GetFileName(Environment.ProcessPath), "LocalCloudLab.exe", StringComparison.OrdinalIgnoreCase) &&
    File.Exists(Path.Combine(AppContext.BaseDirectory, "web.config"));
var builder = isPublishedExecutable
    ? WebApplication.CreateBuilder(new WebApplicationOptions
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory,
    })
    : WebApplication.CreateBuilder(args);
// DB パスはコンテンツルート基準。外部キー制約を有効にしてから接続を登録する。
var path=Path.GetFullPath(builder.Configuration["Lab:DatabasePath"]??"App_Data/localcloudlab.db",builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
var connection=new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true}.ToString();
builder.Services.AddDbContext<LabDbContext>(o=>o.UseSqlite(connection));
builder.Services.AddControllersWithViews(o=>{o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());o.Filters.Add<SaveLabChangesFilter>();});
builder.Services.Configure<RequestLocalizationOptions>(options=>{
    var supported=new[] { new CultureInfo("en-US"),new CultureInfo("ja-JP") };
    options.DefaultRequestCulture=new RequestCulture("en-US");
    options.SupportedCultures=supported;
    options.SupportedUICultures=supported;
    options.RequestCultureProviders=[new CookieRequestCultureProvider()];
});
builder.Services.AddDistributedMemoryCache(); builder.Services.AddSession(); builder.Services.AddScoped<CloudStore>(); builder.Services.AddSingleton<CliService>(); builder.Services.AddSingleton<AwsCliService>(); builder.Services.AddSingleton<SshPasswordManager>();
builder.Services.AddSingleton<SshServerService>();
builder.Services.AddHostedService(sp=>sp.GetRequiredService<SshServerService>());
var app=builder.Build();
// リクエストを受け付ける前に、既存データを保持しながらスキーマを最新にする。
using(var scope=app.Services.CreateScope())scope.ServiceProvider.GetRequiredService<LabDbContext>().Database.Migrate();
app.UseExceptionHandler(error=>error.Run(ctx=>{ctx.Response.StatusCode=500;return ctx.Response.WriteAsync("Internal server error.");}));
app.UseRequestLocalization(); app.UseStaticFiles(); app.UseSession();
// 同一プロセス内のリクエストを、空き IP の選択から DB 保存まで直列化する。別プロセス間の排他ではない。
var consoleGate=new SemaphoreSlim(1);
app.Use(async (ctx,next)=>{
    ctx.Response.Headers.CacheControl="no-store";
    if(ctx.Request.Path!="/Auth/Login" && ctx.Request.Path!="/Language/Set" && ctx.Session.GetString("user")==null){ctx.Response.Redirect("/Auth/Login");return;}
    await consoleGate.WaitAsync(ctx.RequestAborted);
    try { await next(); } finally { consoleGate.Release(); }
});
app.MapControllerRoute(name:"default",pattern:"{controller=Home}/{action=Index}/{id?}"); app.Run();
