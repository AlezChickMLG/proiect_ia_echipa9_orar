namespace OrarNsga2
{
    public class Grupa
    {
        public string Id { get; set; } = string.Empty;

        public int AnStudiu { get; set; }

        public string Serie { get; set; } = string.Empty;

        public List<string> Semigrupe { get; set; } = new();

        public int NrStudenti { get; set; }
    }
}