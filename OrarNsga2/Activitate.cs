namespace OrarNsga2
{
    public class Activitate
    {
        public string Id { get; set; } = string.Empty;

        public int AnStudiu { get; set; }

        public string Serie { get; set; } = string.Empty;

        public string Materie { get; set; } = string.Empty;

        public string Tip { get; set; } = string.Empty;

        public string Frecventa { get; set; } = "saptamanal";

        public string Profesor { get; set; } = string.Empty;

        public List<string> Participanti { get; set; } = new();
    }
}