using Code101.Kit;
using Code101.NotificationsService.Data;
using Code101.NotificationsService.Endpoints;
using Code101.NotificationsService.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("notifications-service");
builder.Services.AddKitData<NotificationsDbContext>(builder.Configuration);
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// This service only consumes: it has no outbox and no relay.
builder.Services.AddKitConsumer<NotificationsDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<NotificationsDbContext>, NotificationHandlers>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapNotifications();

app.Run();
