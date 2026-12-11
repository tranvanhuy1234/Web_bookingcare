# Unit of Work — BookingCare giai đoạn 3

## Vai trò

EF AppDbContext đã theo dõi entity và lưu thay đổi. IUnitOfWork trong Application cung cấp ranh giới persistence/transaction mà không lộ DbContext, DbSet hay IDbContextTransaction. UnitOfWork trong Infrastructure nhận cùng scoped AppDbContext với các repository; không giữ 17 repository, không lấy repository động và không là Service Locator.

Repository chỉ stage thay đổi. SaveChanges duy nhất ở UoW tránh một repository lưu nửa use case trước khi repository khác hoàn thành. Service tương lai inject đúng repository cần dùng và IUnitOfWork.

## Một lần lưu

SaveChangesAsync gọi context.SaveChangesAsync(cancellationToken), trả số state entry theo hợp đồng EF. Không ngầm mở explicit transaction; EF quản lý transaction cho một lần save trên SQL Server. Không giả lập thành công/nuốt DbUpdateException hoặc DbUpdateConcurrencyException.

## Explicit transaction

IUnitOfWork có BeginTransactionAsync(IsolationLevel,...), SaveChangesAsync, CommitTransactionAsync, RollbackTransactionAsync và HasActiveTransaction. IsolationLevel từ System.Data độc lập EF, mặc định ReadCommitted; không tự áp Serializable. Không hỗ trợ transaction lồng, transaction khác scope hoặc transaction được mở ngoài UoW. Không bật execution retry strategy mới; nếu sau này bật retry cần thiết kế idempotency/transaction execution phù hợp.

Commit không save ngầm. Nếu ChangeTracker còn pending changes, Commit ném InvalidOperationException và **giữ transaction** để caller chủ động Save rồi Commit hoặc Rollback; Dispose của scope vẫn cleanup. Đây là lỗi tiền điều kiện có thể sửa, khác lỗi I/O khiến đơn vị công việc không còn dùng được.

Sau Save thành công, Commit gọi provider.CommitAsync(token), giải phóng transaction và HasActiveTransaction=false. Có thể tiếp tục dùng UoW sau commit thành công nếu vẫn cùng scope.

## Rollback và ChangeTracker

Rollback transaction bằng token cleanup CancellationToken.None để request cancellation không ngắt việc dọn. Dispose transaction trong finally, ChangeTracker.Clear. Identity/entity đã Save nhưng rollback không phản ánh DB nữa, không được tiếp tục dùng như dữ liệu đã lưu.

**Sau rollback hoặc lỗi Save/Begin/Commit I/O, UoW bị đánh dấu không thể tái sử dụng.** HasActiveTransaction=false sau khi nhả ownership; mọi Save/Begin/Commit tiếp theo bị từ chối. Kết thúc DI scope và mở đơn vị công việc mới. Clear tracker ngăn accidental Save lại các entity vừa rollback; caller vẫn không được reattach object cũ để retry máy móc.

Commit/Rollback khi không có transaction ném InvalidOperationException. HasActiveTransaction không là bằng chứng chắc chắn transaction đã rollback trên server nếu kết nối/provider cleanup báo lỗi.

## Cancellation và exception

- Query/save/begin/commit nhận và chuyển CancellationToken đến EF.
- Khi Save/Begin/Commit ném lỗi, cleanup rollback/dispose chạy với token không bị hủy, clear tracker và ném lại **lỗi gốc** bằng throw.
- Rollback chủ động cleanup trước rồi ThrowIfCancellationRequested; caller bị hủy vẫn nhận OperationCanceledException sau khi cleanup hoàn tất.
- Nếu cleanup cũng lỗi trong lúc xử lý lỗi gốc, giữ lỗi gốc và đính AggregateException tại Exception.Data["UnitOfWork.CleanupFailure"]. Không để lỗi cleanup che nguyên nhân đầu tiên.
- Nếu rollback/cleanup chủ động lỗi mà không có lỗi gốc, ném AggregateException; không báo thành công.
- Commit lỗi do mất kết nối có thể có kết quả server không xác định. Không tự retry nghiệp vụ, không hứa rollback đã thành công khi cleanup lỗi.

Integration test có fault injection SaveChangesInterceptor/DbTransactionInterceptor trên SQL Server để kiểm tra giữ lỗi gốc và báo cleanup failure; đây không phải giả lập SQL Server constraint bằng InMemory.

## Dispose

IUnitOfWork hỗ trợ IAsyncDisposable để DI async scope giải phóng transaction. DisposeAsync idempotent, rollback nếu còn transaction; **không dispose DbContext** do DI sở hữu. Dùng await using scope trong tests/worker tương lai. DbContext sẽ được scope quản lý riêng.

## Ví dụ orchestration tương lai

```csharp
await unitOfWork.BeginTransactionAsync(cancellationToken: cancellationToken);
try
{
    // Thao tác dữ liệu qua các repository đã inject.
    await unitOfWork.SaveChangesAsync(cancellationToken);
    await unitOfWork.CommitTransactionAsync(cancellationToken);
}
catch (Exception original)
{
    if (unitOfWork.HasActiveTransaction)
    {
        try { await unitOfWork.RollbackTransactionAsync(CancellationToken.None); }
        catch (Exception cleanup) { original.Data["Caller.RollbackFailure"] = cleanup; }
    }
    throw; // Không che mất lỗi gốc.
}
```

Ví dụ chỉ giải thích nền tảng; chưa tạo booking/token/chat service. Transaction không thay thế filtered unique index, rowversion, khóa hoặc isolation phù hợp để giải quyết race condition.

## Kiểm chứng

Tests dùng database test mới, không BookingCareDB chính. Commit/rollback được xác minh qua context hoặc DI scope độc lập; có test rollback sau Save, pending commit, cancellation, scope Dispose, nested transaction, stale rowversion và cleanup failure. Không chỉ kiểm tra ChangeTracker.
