using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class ExpensesViewModel : BaseModuleViewModel
{
    private TripExpense? _selectedExpense;
    private TransportOrder? _selectedOrder;
    private string _expenseType = "Parcare";
    private decimal _amountRon = 80;
    private string _receiptNumber = string.Empty;

    public ExpensesViewModel(SessionService session) : base(session, "Cheltuieli de Cursa si Deconturi")
    {
        AddExpenseCommand = new AsyncRelayCommand(AddExpenseAsync, () => SelectedOrder is not null, HandleException);
        VerifyCommand = new AsyncRelayCommand(VerifyExpenseAsync, () => IsDispecer && SelectedExpense is not null && SelectedExpense.Status == "InAsteptare", HandleException);
        ApproveCommand = new AsyncRelayCommand(() => DecideAsync("Aprobat"), () => IsManager && SelectedExpense is not null, HandleException);
        RejectCommand = new AsyncRelayCommand(() => DecideAsync("Respins"), () => IsManager && SelectedExpense is not null, HandleException);
    }

    public ObservableCollection<TripExpense> Expenses { get; } = new();
    public ObservableCollection<TransportOrder> Orders { get; } = new();
    public string[] ExpenseTypes { get; } = ["Parcare", "TaxaDrum", "Diurna", "Vigneta", "Altele"];

    public TripExpense? SelectedExpense { get => _selectedExpense; set => SetProperty(ref _selectedExpense, value); }
    public TransportOrder? SelectedOrder { get => _selectedOrder; set => SetProperty(ref _selectedOrder, value); }
    public string ExpenseType { get => _expenseType; set => SetProperty(ref _expenseType, value); }
    public decimal AmountRon { get => _amountRon; set => SetProperty(ref _amountRon, value); }
    public string ReceiptNumber { get => _receiptNumber; set => SetProperty(ref _receiptNumber, value); }

    public AsyncRelayCommand AddExpenseCommand { get; }
    public AsyncRelayCommand VerifyCommand { get; }
    public AsyncRelayCommand ApproveCommand { get; }
    public AsyncRelayCommand RejectCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<TripExpense> query = db.TripExpenses
            .Include(e => e.Order)
            .Include(e => e.Driver)
            .Include(e => e.VerifiedByUser)
            .Include(e => e.ApprovedByUser)
            .AsNoTracking();

        if (IsSofer)
            query = query.Where(e => e.DriverId == Session.UserId);

        var list = await query.OrderByDescending(e => e.ExpenseId).ToListAsync();
        Expenses.Clear();
        foreach (var e in list) Expenses.Add(e);

        IQueryable<TransportOrder> orderQuery = db.TransportOrders.AsNoTracking();
        if (IsSofer) orderQuery = orderQuery.Where(o => o.AssignedDriverId == Session.UserId);
        var orders = await orderQuery.OrderByDescending(o => o.OrderId).ToListAsync();
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        SelectedOrder ??= Orders.FirstOrDefault();
    }

    private async Task AddExpenseAsync()
    {
        ClearMessages();
        if (SelectedOrder is null || AmountRon <= 0 || string.IsNullOrWhiteSpace(ReceiptNumber))
        {
            ErrorMessage = "Selectati comanda, introduceti o suma pozitiva si numarul bonului.";
            return;
        }

        await using var db = DbContextFactory.Create();
        db.TripExpenses.Add(new TripExpense
        {
            OrderId = SelectedOrder.OrderId,
            DriverId = Session.UserId,
            ExpenseType = ExpenseType,
            AmountRon = AmountRon,
            ReceiptNumber = ReceiptNumber.Trim(),
            ExpenseDate = DateTime.Today,
            Status = "InAsteptare"
        });
        await db.SaveChangesAsync();

        ReceiptNumber = string.Empty;
        await LoadAsync();
        StatusMessage = "Cheltuiala a fost adaugata si trimisa spre verificare.";
    }

    private async Task VerifyExpenseAsync()
    {
        if (SelectedExpense is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.TripExpenses.FirstOrDefaultAsync(e => e.ExpenseId == SelectedExpense.ExpenseId);
        if (entity is null) return;

        entity.Status = "VerificatDispecer";
        entity.VerifiedByUserId = Session.UserId;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = "Decont verificat de Dispecer si trimis spre aprobarea Managerului.";
    }

    private async Task DecideAsync(string decision)
    {
        if (SelectedExpense is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.TripExpenses.FirstOrDefaultAsync(e => e.ExpenseId == SelectedExpense.ExpenseId);
        if (entity is null) return;

        entity.Status = decision;
        entity.ApprovedByUserId = Session.UserId;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Decontul a fost marcat ca '{decision}'.";
    }
}
