using FreeSql;
using LinkWinFile.Api.Filters;
using LinkWinFile.Api.Middlewares;
using LinkWinFile.Repo;
using LinkWinFile.Serv;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

var connection = builder.Configuration["Db:File"]
    ?? throw new InvalidOperationException("缺少 Db:File 连接串");

builder.Services.AddSingleton<IFreeSql>(_ =>
{
    var db = new FreeSqlBuilder()
        .UseConnectionString(DataType.SqlServer, connection)
        .UseAutoSyncStructure(false)
        .Build();
    if (builder.Configuration.GetValue<bool>("Db:LogSql"))
    {
        db.Aop.CurdAfter += (_, e) =>
            Log.Debug("[LinkWinFile] ({Elapsed}ms) {Sql}", e.ElapsedMilliseconds, e.Sql);
    }
    return db;
});

var storage = builder.Configuration.GetSection("Storage").Get<StorageOptions>() ?? new StorageOptions();
var storageRoot = storage.Root;
if (!Path.IsPathRooted(storageRoot))
    storageRoot = Path.Combine(builder.Environment.ContentRootPath, string.IsNullOrWhiteSpace(storageRoot) ? "storage" : storageRoot);
var objectStore = RoutingObjectStore.Create(storageRoot, storage);
builder.Services.AddSingleton<IObjectStore>(objectStore);
builder.Services.AddScoped<FileRepository>();
builder.Services.AddScoped<IBucketService, BucketService>();
builder.Services.AddScoped<FileService>();
builder.Services.AddScoped<IFileService>(sp => sp.GetRequiredService<FileService>());
builder.Services.AddScoped<IChunkedUploadService, ChunkedUploadService>();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 128 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 128 * 1024 * 1024;
});

builder.Services.AddControllers(options => options.Filters.Add<ApiResultFilter>());
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "LinkWinFile.Api", Version = "v1" }));
builder.Services.AddHealthChecks().AddSqlServer(connection, name: "LinkWinFile");

var app = builder.Build();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors();
if (builder.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapControllers();
app.MapHealthChecks("/health");
Log.Information("对象存储: {Summary}", objectStore.Summary);
Log.Information("LinkWinFile.Api starting");
app.Run();
