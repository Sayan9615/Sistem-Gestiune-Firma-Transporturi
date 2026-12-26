using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class DriverHoursViewModel : BaseModuleViewModel
{
    private DateTime _logDate = DateTime.Today;
    private string _shiftStart = "07:00";
    private string _shiftEnd = "15:30";
    private decimal _drivingHours = 7.5m;
    private int _restMinutes = 45;
    private string _notes = string.Empty;
    private decimal _remainingHoursToday = 9.0m;

    public DriverHoursViewModel(SessionService session) : base(session, "Timpi de Conducere, Odihna si Pontaj")
    {
        AddTimeLogCommand = new AsyncRelayCommand(AddTimeLogAsync, () => IsSofer, HandleException);
    }

    public ObservableCollection<DriverTimeLog> TimeLogs { get; } = new();

    public DateTime LogDate { get => _logDate; set => SetProperty(ref _logDate, value); }
    public string ShiftStart { get => _shiftStart; set => SetProperty(ref _shiftStart, value); }
    public string ShiftEnd { get => _shiftEnd; set => SetProperty(ref _shiftEnd, value); }
    public decimal DrivingHours { get => _drivingHours; set => SetProperty(ref _drivingHours, value); }
    public int RestMinutes { get => _restMinutes; set => SetProperty(ref _restMinutes, value); }
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

    public decimal RemainingHoursToday
    {
        get => _remainingHoursToday;
        private set => SetProperty(ref _remainingHoursToday, value);
    }

    public AsyncRelayCommand AddTimeLogCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<DriverTimeLog> query = db.DriverTimeLogs.Include(t => t.Driver).AsNoTracking();
        if (IsSofer)
            query = query.Where(t => t.DriverId == Session.UserId);

        var logs = await query.OrderByDescending(t => t.LogDate).ThenByDescending(t => t.TimeLogId).ToListAsync();
        TimeLogs.Clear();
        foreach (var l in logs) TimeLogs.Add(l);

        if (IsSofer)
        {
            var drivenToday = logs.Where(l => l.LogDate.Date == DateTime.Today).Sum(l => l.DrivingHours);
            RemainingHoursToday = Math.Max(0m, 9.0m - drivenToday);
        }
    }

    private async Task AddTimeLogAsync()
    {
        ClearMessages();
        if (DrivingHours < 0m || DrivingHours > 24m || RestMinutes < 0)
        {
            ErrorMessage = "Orele conduse trebuie sa fie intre 0 si 24, iar pauza >= 0 minute.";
            return;
        }
        if (!TimeSpan.TryParse(ShiftStart, out var start))
        {
            ErrorMessage = "Ora de inceput invalida (folositi formatul HH:mm, ex: 07:00).";
            return;
        }

        TimeSpan? end = null;
        if (!string.IsNullOrWhiteSpace(ShiftEnd))
        {
            if (!TimeSpan.TryParse(ShiftEnd, out var parsedEnd))
            {
                ErrorMessage = "Ora de sfarsit invalida (folositi formatul HH:mm).";
                return;
            }
            end = parsedEnd;
        }

        await using var db = DbContextFactory.Create();
        db.DriverTimeLogs.Add(new DriverTimeLog
        {
            DriverId = Session.UserId,
            LogDate = LogDate.Date,
            ShiftStart = start,
            ShiftEnd = end,
            DrivingHours = DrivingHours,
            RestMinutes = RestMinutes,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
        });

        await db.SaveChangesAsync();
        Notes = string.Empty;
        await LoadAsync();
        StatusMessage = "Pontajul a fost inregistrat (trigger-ul SQL verifica automat abaterile de tahograf).";
    }
}
