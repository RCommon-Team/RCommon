namespace Examples.EventHandling.Outbox.Tests;

// OrderPlacedEventHandler.HandledCount is a process-wide static, so test classes that commit an Order
// must not run in parallel or one class's dispatch lands inside another's before/after count window.
public static class OrderPlacedHandlerCollection
{
    public const string Name = "OrderPlacedEventHandler.HandledCount";
}
