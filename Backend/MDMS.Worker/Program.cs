using MDMS.Infrastructure;
using MDMS.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<MeterCommandProcessor>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
