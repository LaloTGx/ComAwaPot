namespace ComAwaPot.Models;

public class Calle
{
    public int CalleId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public ICollection<Toma> Tomas { get; set; }
        = new List<Toma>();
}
