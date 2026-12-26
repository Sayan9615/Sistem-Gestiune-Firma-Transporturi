using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class UsersRbacViewModel : BaseModuleViewModel
{
    private readonly AuthService _authService = new();
    private User? _selectedUser;
    private Role? _newRole;
    private string _newUsername = string.Empty;
    private string _newPassword = string.Empty;
    private string _newFullName = string.Empty;
    private string _newEmail = string.Empty;
    private string _newPhone = string.Empty;
    private string _newLicenseNumber = string.Empty;
    private string _currentPassword = string.Empty;
    private string _changeNewPassword = string.Empty;

    public UsersRbacViewModel(SessionService session) : base(session, "Conturi, Roluri si Profil (RBAC)")
    {
        AddUserCommand = new AsyncRelayCommand(AddUserAsync, () => IsManager, HandleException);
        ToggleActiveCommand = new AsyncRelayCommand(ToggleActiveAsync, () => IsManager && SelectedUser is not null, HandleException);
        ChangePasswordCommand = new AsyncRelayCommand(ChangePasswordAsync, onError: HandleException);
    }

    public ObservableCollection<User> Users { get; } = new();
    public ObservableCollection<Role> Roles { get; } = new();
    public ObservableCollection<LoginAuditLog> AuditLogs { get; } = new();

    public User? CurrentProfile => Session.CurrentUser;
    public User? SelectedUser { get => _selectedUser; set => SetProperty(ref _selectedUser, value); }
    public Role? NewRole { get => _newRole; set => SetProperty(ref _newRole, value); }
    public string NewUsername { get => _newUsername; set => SetProperty(ref _newUsername, value); }
    public string NewPassword { get => _newPassword; set => SetProperty(ref _newPassword, value); }
    public string NewFullName { get => _newFullName; set => SetProperty(ref _newFullName, value); }
    public string NewEmail { get => _newEmail; set => SetProperty(ref _newEmail, value); }
    public string NewPhone { get => _newPhone; set => SetProperty(ref _newPhone, value); }
    public string NewLicenseNumber { get => _newLicenseNumber; set => SetProperty(ref _newLicenseNumber, value); }
    public string CurrentPassword { get => _currentPassword; set => SetProperty(ref _currentPassword, value); }
    public string ChangeNewPassword { get => _changeNewPassword; set => SetProperty(ref _changeNewPassword, value); }

    public AsyncRelayCommand AddUserCommand { get; }
    public AsyncRelayCommand ToggleActiveCommand { get; }
    public AsyncRelayCommand ChangePasswordCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        var roles = await db.Roles.AsNoTracking().OrderBy(r => r.RoleId).ToListAsync();
        Roles.Clear();
        foreach (var r in roles) Roles.Add(r);
        NewRole ??= Roles.LastOrDefault();

        IQueryable<User> usersQuery = db.Users.Include(u => u.Role).AsNoTracking();
        if (IsDispecer)
            usersQuery = usersQuery.Where(u => u.Role.RoleName == "Sofer");
        else if (IsSofer)
            usersQuery = usersQuery.Where(u => u.UserId == Session.UserId);

        var users = await usersQuery.OrderBy(u => u.RoleId).ThenBy(u => u.FullName).ToListAsync();
        Users.Clear();
        foreach (var u in users) Users.Add(u);

        AuditLogs.Clear();
        if (IsManager)
        {
            var logs = await db.LoginAuditLogs
                .OrderByDescending(l => l.LoginTime)
                .Take(40)
                .AsNoTracking()
                .ToListAsync();
            foreach (var l in logs) AuditLogs.Add(l);
        }
    }

    private async Task AddUserAsync()
    {
        ClearMessages();
        if (!IsManager)
        {
            ErrorMessage = "Acces interzis: doar Managerul poate crea conturi noi.";
            return;
        }

        if (NewRole is null || string.IsNullOrWhiteSpace(NewUsername) || string.IsNullOrWhiteSpace(NewPassword) ||
            string.IsNullOrWhiteSpace(NewFullName) || string.IsNullOrWhiteSpace(NewEmail))
        {
            ErrorMessage = "Completati utilizator, parola, nume complet, email si rol.";
            return;
        }

        if (NewPassword.Length < 6)
        {
            ErrorMessage = "Parola initiala trebuie sa aiba cel putin 6 caractere.";
            return;
        }

        var usernameTrim = NewUsername.Trim();
        var emailTrim = NewEmail.Trim();

        await using var db = DbContextFactory.Create();
        if (await db.Users.AnyAsync(u => u.Username == usernameTrim))
        {
            ErrorMessage = $"Utilizatorul '{usernameTrim}' exista deja in baza de date.";
            return;
        }

        if (await db.Users.AnyAsync(u => u.Email == emailTrim))
        {
            ErrorMessage = $"Adresa de email '{emailTrim}' este deja folosita.";
            return;
        }

        var user = new User
        {
            Username = usernameTrim,
            PasswordHash = PasswordHasher.ComputeSha256(NewPassword),
            FullName = NewFullName.Trim(),
            Email = emailTrim,
            Phone = string.IsNullOrWhiteSpace(NewPhone) ? null : NewPhone.Trim(),
            RoleId = NewRole.RoleId,
            IsActive = true,
            LicenseNumber = string.IsNullOrWhiteSpace(NewLicenseNumber) ? null : NewLicenseNumber.Trim(),
            LicenseExpiry = string.IsNullOrWhiteSpace(NewLicenseNumber) ? null : DateTime.Today.AddYears(2),
            AvailabilityStatus = "Liber"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        NewUsername = NewPassword = NewFullName = NewEmail = NewPhone = NewLicenseNumber = string.Empty;
        await LoadAsync();
        StatusMessage = $"Contul '{user.Username}' a fost creat cu rolul {NewRole.RoleName}.";
    }

    private async Task ToggleActiveAsync()
    {
        if (SelectedUser is null) return;
        ClearMessages();
        if (SelectedUser.UserId == Session.UserId)
        {
            ErrorMessage = "Nu va puteti dezactiva propriul cont.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var entity = await db.Users.FirstOrDefaultAsync(u => u.UserId == SelectedUser.UserId);
        if (entity is null) return;

        entity.IsActive = !entity.IsActive;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Contul '{entity.Username}' este acum {(entity.IsActive ? "ACTIV" : "DEZACTIVAT")}.";
    }

    private async Task ChangePasswordAsync()
    {
        ClearMessages();
        var res = await _authService.ChangePasswordAsync(Session.UserId, CurrentPassword, ChangeNewPassword);
        if (!res.Success)
        {
            ErrorMessage = res.Message;
            return;
        }
        CurrentPassword = ChangeNewPassword = string.Empty;
        StatusMessage = res.Message;
    }
}
