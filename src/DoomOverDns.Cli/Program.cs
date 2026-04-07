namespace DoomOverDns.Cli;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var command = CliParser.Parse(args);
            return await CliApplication.RunAsync(command);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }
}
