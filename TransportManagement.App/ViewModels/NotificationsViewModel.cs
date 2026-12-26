using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class NotificationsViewModel : BaseModuleViewModel
{
    private Notification? _selectedNotification;
    private User? _selectedRecipient;
    private string _priority = "Normal";
    private string _messageTitle = string.Empty;
    private string _messageBody = string.Empty;
    private bool _broadcastToAll;

    public NotificationsViewModel(SessionService session) : base(session, "Notificari, Alerte si Mesagerie Interna")
    {
        SendCommand = new AsyncRelayCommand(SendNotificationAsync, onError: HandleException);
        MarkReadCommand = new AsyncRelayCommand(MarkAsReadAsync, () => SelectedNotification is not null && !SelectedNotification.IsRead, HandleException);
    }

    public ObservableCollection<Notification> Notifications { get; } = new();
    public ObservableCollection<User> Recipients { get; } = new();
    public string[] Priorities { get; } = ["Normal", "Ridicata", "Critica"];

    public Notification? SelectedNotification { get => _selectedNotification; set => SetProperty(ref _selectedNotification, value); }
    public User? SelectedRecipient { get => _selectedRecipient; set => SetProperty(ref _selectedRecipient, value); }
    public string Priority { get => _priority; set => SetProperty(ref _priority, value); }
    public string MessageTitle { get => _messageTitle; set => SetProperty(ref _messageTitle, value); }
    public string MessageBody { get => _messageBody; set => SetProperty(ref _messageBody, value); }
    public bool BroadcastToAll { get => _broadcastToAll; set => SetProperty(ref _broadcastToAll, value); }

    public AsyncRelayCommand SendCommand { get; }
    public AsyncRelayCommand MarkReadCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        var items = await db.Notifications
            .Include(n => n.SenderUser)
            .Include(n => n.RecipientUser)
            .Include(n => n.RecipientRole)
            .Where(n => n.RecipientUserId == Session.UserId
                     || n.SenderUserId == Session.UserId
                     || n.RecipientRoleId == Session.RoleId
                     || (n.RecipientUserId == null && n.RecipientRoleId == null))
            .OrderByDescending(n => n.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        Notifications.Clear();
        foreach (var n in items) Notifications.Add(n);

        var users = await db.Users
            .Include(u => u.Role)
            .Where(u => u.IsActive && u.UserId != Session.UserId)
            .OrderBy(u => u.RoleId).ThenBy(u => u.FullName)
            .AsNoTracking()
            .ToListAsync();
        Recipients.Clear();
        foreach (var u in users) Recipients.Add(u);
        SelectedRecipient ??= Recipients.FirstOrDefault();
    }

    private async Task SendNotificationAsync()
    {
        ClearMessages();
        if (string.IsNullOrWhiteSpace(MessageTitle) || string.IsNullOrWhiteSpace(MessageBody))
        {
            ErrorMessage = "Completati titlul si continutul mesajului.";
            return;
        }

        if (!BroadcastToAll && SelectedRecipient is null)
        {
            ErrorMessage = "Selectati un destinatar sau bifati trimiterea catre toata firma.";
            return;
        }

        await using var db = DbContextFactory.Create();
        db.Notifications.Add(new Notification
        {
            SenderUserId = Session.UserId,
            RecipientUserId = (BroadcastToAll && IsManagerOrDispecer) ? null : SelectedRecipient?.UserId,
            Priority = Priority,
            Title = MessageTitle.Trim(),
            Message = MessageBody.Trim(),
            IsRead = false,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        MessageTitle = MessageBody = string.Empty;
        await LoadAsync();
        StatusMessage = "Mesajul / notificarea a fost trimisa.";
    }

    private async Task MarkAsReadAsync()
    {
        if (SelectedNotification is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Notifications.FirstOrDefaultAsync(n => n.NotificationId == SelectedNotification.NotificationId);
        if (entity is null) return;

        entity.IsRead = true;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = "Notificare marcata ca citita.";
    }
}
