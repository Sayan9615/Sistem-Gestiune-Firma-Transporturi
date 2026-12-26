using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class DocumentsViewModel : BaseModuleViewModel
{
    private TransportDocument? _selectedDocument;
    private TransportOrder? _selectedOrder;
    private string _documentType = "POD";
    private string _documentNumber = string.Empty;
    private string _filePath = @"\\docs\pod_nou.pdf";
    private string _deliveryNotes = string.Empty;

    public DocumentsViewModel(SessionService session) : base(session, "Documente Transport (CMR / Avize / POD)")
    {
        AddDocumentCommand = new AsyncRelayCommand(AddDocumentAsync, () => SelectedOrder is not null, HandleException);
        ValidateDocumentCommand = new AsyncRelayCommand(ValidateDocumentAsync, () => IsManagerOrDispecer && SelectedDocument is not null && !SelectedDocument.IsValidated, HandleException);
    }

    public ObservableCollection<TransportDocument> Documents { get; } = new();
    public ObservableCollection<TransportOrder> Orders { get; } = new();
    public string[] DocumentTypes { get; } = ["POD", "CMR", "AvizInsotire", "Altele"];

    public TransportDocument? SelectedDocument { get => _selectedDocument; set => SetProperty(ref _selectedDocument, value); }
    public TransportOrder? SelectedOrder { get => _selectedOrder; set => SetProperty(ref _selectedOrder, value); }
    public string DocumentType { get => _documentType; set => SetProperty(ref _documentType, value); }
    public string DocumentNumber { get => _documentNumber; set => SetProperty(ref _documentNumber, value); }
    public string FilePath { get => _filePath; set => SetProperty(ref _filePath, value); }
    public string DeliveryNotes { get => _deliveryNotes; set => SetProperty(ref _deliveryNotes, value); }

    public AsyncRelayCommand AddDocumentCommand { get; }
    public AsyncRelayCommand ValidateDocumentCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<TransportDocument> query = db.TransportDocuments
            .Include(d => d.Order)
            .Include(d => d.UploadedByUser)
            .Include(d => d.ValidatedByUser)
            .AsNoTracking();

        if (IsSofer)
            query = query.Where(d => d.Order.AssignedDriverId == Session.UserId);

        var docs = await query.OrderByDescending(d => d.UploadedAt).ToListAsync();
        Documents.Clear();
        foreach (var d in docs) Documents.Add(d);

        IQueryable<TransportOrder> orderQuery = db.TransportOrders.AsNoTracking();
        if (IsSofer) orderQuery = orderQuery.Where(o => o.AssignedDriverId == Session.UserId);
        var orders = await orderQuery.OrderByDescending(o => o.OrderId).ToListAsync();
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        SelectedOrder ??= Orders.FirstOrDefault();
    }

    private async Task AddDocumentAsync()
    {
        ClearMessages();
        if (SelectedOrder is null || string.IsNullOrWhiteSpace(DocumentNumber))
        {
            ErrorMessage = "Selectati comanda si introduceti numarul documentului.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var doc = new TransportDocument
        {
            OrderId = SelectedOrder.OrderId,
            DocumentType = DocumentType,
            DocumentNumber = DocumentNumber.Trim(),
            FilePath = string.IsNullOrWhiteSpace(FilePath) ? null : FilePath.Trim(),
            DeliveryNotes = string.IsNullOrWhiteSpace(DeliveryNotes) ? null : DeliveryNotes.Trim(),
            UploadedByUserId = Session.UserId,
            IsValidated = IsManagerOrDispecer,
            ValidatedByUserId = IsManagerOrDispecer ? Session.UserId : null
        };

        db.TransportDocuments.Add(doc);
        await db.SaveChangesAsync();

        DocumentNumber = DeliveryNotes = string.Empty;
        await LoadAsync();
        StatusMessage = $"Documentul {doc.DocumentType} ({doc.DocumentNumber}) a fost incarcat.";
    }

    private async Task ValidateDocumentAsync()
    {
        if (SelectedDocument is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.TransportDocuments.FirstOrDefaultAsync(d => d.DocumentId == SelectedDocument.DocumentId);
        if (entity is null) return;

        entity.IsValidated = true;
        entity.ValidatedByUserId = Session.UserId;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Documentul {entity.DocumentNumber} a fost validat.";
    }
}
