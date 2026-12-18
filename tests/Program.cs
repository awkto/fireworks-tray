foreach (var (credit, used, expected, level) in new[] {
    (41, 10, 41, 0), (90, 75, 25, 1), (0, 0, 0, 2), (41, 101, 0, 2), (-1, 0, 0, 2)
}) {
    var b = new Billing("demo", credit, used, 100);
    if (b.Remaining != expected || b.Level(25) != level) throw new Exception("Budget mismatch");
}
if (new Billing("demo", 1, 0, 9999999).CapText != "∞" || new Billing("demo", 1, 0, 100).CapText != "$100.00") throw new Exception("Cap display");
if (args.Contains("--live")) {
    var result = await Billing.Read(Console.ReadLine()!.Trim(), "");
    Console.WriteLine(Billing.Money(result.Remaining));
}
Console.WriteLine("Passed");
