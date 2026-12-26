using NUnitLite;
static class Program { static int Main(string[] args) => new AutoRun(typeof(Program).Assembly).Execute(args.Length > 0 ? args : new[] { "--noresult", "--workers=4" }); }
