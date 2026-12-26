using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class InvoicesViewModel : BaseModuleViewModel
{
    private Invoice? _selectedInvoice;
    private TransportOrder? _selectedOrderToInvoice;
    private decimal _paymentAmount;

    public InvoicesViewModel(SessionService session) : base(session, "Facturare si Incasari Clienti")
    {
        EmitInvoiceCommand = new AsyncRelayCommand(EmitInvoiceViaSpAsync, () => IsManager && SelectedOrderToInvoice is not null, HandleException);
        RecordPaymentCommand = new AsyncRelayCommand(RecordPaymentAsync, () => IsManager && SelectedInvoice is not null, HandleException);
        MarkOverdueCommand = new AsyncRelayCommand(MarkOverdueAsync, () => IsManager && SelectedInvoice is not null, HandleException);
    }

    public ObservableCollection<Invoice> Invoices { get; } = new();
    public ObservableCollection<TransportOrder> OrdersReadyToInvoice { get; } = new();

    public Invoice? SelectedInvoice { get => _selectedInvoice; set => SetProperty(ref _selectedInvoice, value); }
    public TransportOrder? SelectedOrderToInvoice { get => _selectedOrderToInvoice; set => SetProperty(ref _selectedOrderToInvoice, value); }
    public decimal PaymentAmount { get => _paymentAmount; set => SetProperty(ref _paymentAmount, value); }

    public AsyncRelayCommand EmitInvoiceCommand { get; }
    public AsyncRelayCommand RecordPaymentCommand { get; }
    public AsyncRelayCommand MarkOverdueCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        var invoices = await db.Invoices
            .Include(i => i.Order)
            .Include(i => i.Client)
            .Include(i => i.IssuedByUser)
            .AsNoTracking()
            .OrderByDescending(i => i.InvoiceId)
            .ToListAsync();

        Invoices.Clear();
        foreach (var inv in invoices) Invoices.Add(inv);

        var invoicedOrderIds = invoices.Select(i => i.OrderId).ToHashSet();
        var readyOrders = await db.TransportOrders
            .Include(o => o.Client)
            .Where(o => (o.Status == "Livrata" || o.Status == "GataDeFacturat") && !invoicedOrderIds.Contains(o.OrderId))
            .AsNoTracking()
            .OrderByDescending(o => o.OrderId)
            .ToListAsync();

        OrdersReadyToInvoice.Clear();
        foreach (var o in readyOrders) OrdersReadyToInvoice.Add(o);
        SelectedOrderToInvoice ??= OrdersReadyToInvoice.FirstOrDefault();
    }

    private async Task EmitInvoiceViaSpAsync()
    {
        if (SelectedOrderToInvoice is null) return;
        ClearMessages();
        if (!IsManager)
        {
            ErrorMessage = "Acces interzis: doar Managerul poate emite facturi.";
            return;
        }

        await using var db = DbContextFactory.Create();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC sp_CreateInvoiceForOrder @OrderId={SelectedOrderToInvoice.OrderId}, @IssuedByUserId={Session.UserId}, @DueDays={30}");

        await LoadAsync();
        StatusMessage = "Factura a fost emisa cu TVA 19% prin procedura stocata (tranzactie).";
    }

    private async Task RecordPaymentAsync()
    {
        if (SelectedInvoice is null) return;
        ClearMessages();
        if (PaymentAmount <= 0)
        {
            ErrorMessage = "Introduceti o suma pozitiva pentru incasare.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var entity = await db.Invoices.FirstOrDefaultAsync(i => i.InvoiceId == SelectedInvoice.InvoiceId);
        if (entity is null) return;

        entity.PaidAmountRon += PaymentAmount;
        entity.PaymentStatus = entity.PaidAmountRon >= entity.TotalAmountRon ? "Achitata" : "AchitataPartial";
        await db.SaveChangesAsync();

        PaymentAmount = 0;
        await LoadAsync();
        StatusMessage = $"Incasare inregistrata. Status factura: {entity.PaymentStatus} (trigger-ul SQL actualizeaza restanta clientului).";
    }

    private async Task MarkOverdueAsync()
    {
        if (SelectedInvoice is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Invoices.FirstOrDefaultAsync(i => i.InvoiceId == SelectedInvoice.InvoiceId);
        if (entity is null) return;

        entity.PaymentStatus = "Restanta";
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Factura {entity.InvoiceNumber} marcata ca RESTANTA (clientul este marcat automat cu restante).";
    }
}
