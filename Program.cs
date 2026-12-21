using System.Diagnostics;

// ============================================================
// 第22問の選択肢A：
// 共通インターフェースを実装するラッパークラスで本来の
// ユースケースを包み、組み立ての側で重ねて使う。
//
// 実行ログの記録と処理時間の計測を、各ユースケースへ
// コピーせずに後付けするサンプルです。
// ============================================================

var logger = new ConsoleLogger();

// 組み立て：内側に本来のユースケース、外側にログ用ラッパーを重ねる。
// 実務ではDIコンテナの登録でこの組み立てを行う。
IUseCase<ApproveProductionOrderCommand> approveUseCase =
    new LoggingUseCaseDecorator<ApproveProductionOrderCommand>(
        new ApproveProductionOrderUseCase(),
        logger);

IUseCase<AllocateStockCommand> allocateUseCase =
    new LoggingUseCaseDecorator<AllocateStockCommand>(
        new AllocateStockUseCase(),
        logger);

// 呼び出し側は共通インターフェースだけを見る。
// ラッパーが付いていることは知らない。
await approveUseCase.ExecuteAsync(
    new ApproveProductionOrderCommand("MO-2026-001"));

Console.WriteLine();

await allocateUseCase.ExecuteAsync(
    new AllocateStockCommand("MO-2026-001", "部品A", 100));

Console.WriteLine();

// 例外が発生しても、終了ログと処理時間が記録されることを確認する。
IUseCase<ApproveProductionOrderCommand> failingUseCase =
    new LoggingUseCaseDecorator<ApproveProductionOrderCommand>(
        new ApproveProductionOrderUseCase(),
        logger);

try
{
    await failingUseCase.ExecuteAsync(
        new ApproveProductionOrderCommand("MO-UNKNOWN"));
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"呼び出し側で例外を受け取りました: {ex.Message}");
}

// ---------- 共通インターフェース ----------

public interface IUseCase<TCommand>
{
    Task ExecuteAsync(TCommand command);
}

// ---------- コマンド ----------

public sealed record ApproveProductionOrderCommand(string OrderNo);

public sealed record AllocateStockCommand(
    string OrderNo, string PartName, int Quantity);

// ---------- 本来のユースケース ----------
// 業務処理だけに集中し、ログや計測のコードは持たない。

public sealed class ApproveProductionOrderUseCase
    : IUseCase<ApproveProductionOrderCommand>
{
    public async Task ExecuteAsync(ApproveProductionOrderCommand command)
    {
        await Task.Delay(50); // DBアクセスなどの代わり

        if (command.OrderNo == "MO-UNKNOWN")
            throw new InvalidOperationException(
                $"生産指示が見つかりません: {command.OrderNo}");

        Console.WriteLine($"生産指示を承認しました: {command.OrderNo}");
    }
}

public sealed class AllocateStockUseCase
    : IUseCase<AllocateStockCommand>
{
    public async Task ExecuteAsync(AllocateStockCommand command)
    {
        await Task.Delay(30); // DBアクセスなどの代わり

        Console.WriteLine(
            $"在庫を割り当てました: {command.OrderNo} / " +
            $"{command.PartName} x {command.Quantity}");
    }
}

// ---------- Decorator（ラッパー） ----------
// 同じインターフェースを実装し、内側のユースケースを包む。
// どのユースケースにも同じラッパーを重ねられる。

public sealed class LoggingUseCaseDecorator<TCommand>
    : IUseCase<TCommand>
{
    private readonly IUseCase<TCommand> _inner;
    private readonly ILogger _logger;

    public LoggingUseCaseDecorator(IUseCase<TCommand> inner, ILogger logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task ExecuteAsync(TCommand command)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.Log($"開始: {typeof(TCommand).Name}");

        try
        {
            await _inner.ExecuteAsync(command);
        }
        finally
        {
            // 成功しても例外でも、終了と処理時間を記録する。
            _logger.Log(
                $"終了: {typeof(TCommand).Name} / " +
                $"{stopwatch.ElapsedMilliseconds}ms");
        }
    }
}

// ---------- ロガー ----------
// 実務ではMicrosoft.Extensions.LoggingのILoggerなどを使う。
// ここでは外部パッケージなしで動くよう、最小限のものを用意する。

public interface ILogger
{
    void Log(string message);
}

public sealed class ConsoleLogger : ILogger
{
    public void Log(string message)
        => Console.WriteLine($"[LOG] {message}");
}
