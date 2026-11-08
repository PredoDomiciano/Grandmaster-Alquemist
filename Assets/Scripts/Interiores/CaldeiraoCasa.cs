// Caldeirão de alquimia: criado na aba Criar e colocado dentro ou fora de casa.
public class CaldeiraoCasa : MovelUsavel
{
    public const string NomeItem = "Movel_Caldeirao";

    public override void Usar() => JanelaCaldeirao.Abrir();
}
