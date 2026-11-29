using Microsoft.EntityFrameworkCore;
using SupportChat.Domain.Persistence;
using SupportChat.HistoryWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
