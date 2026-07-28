using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SinergyIT_Staj.BankAPI.BankServiceProvider;
using SinergyIT_Staj.BankAPI.Database;
using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.DbContexts;
using SinergyIT_Staj.ShopAPI;
using SinergyIT_Staj.ShopAPI.CRUD;
using SinergyIT_Staj.ShopAPI.Interfacecs;
using AutoMapper;
using SinergyIT_Staj;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("ShopDbConnection")));
builder.Services.AddDbContext<BankDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("BankDbConnection")));

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IBankService, BankServiceProvider>();
builder.Services.AddScoped<IBankDatabaseWrapper, BankDbService>();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(ProductMapper).Assembly);
});

#region Shop Crud Classes
builder.Services.AddScoped<ShopCreateProduct>();
builder.Services.AddScoped<ShopReadProduct>();
builder.Services.AddScoped<ShopUpdateProduct>();
builder.Services.AddScoped<ShopRemoveProduct>();
#endregion

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<RequestLoggingMiddleware>();

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthorization();

app.MapControllers();

app.Run();