namespace AgendamentoLocal.Server.Demonstracao;

/// <summary>Nomes fictícios para a base de demonstração (prints e vídeo do portfólio).</summary>
public static class NomesDemonstracao
{
    public static readonly string[] Nomes =
    [
        "Ana", "Bruno", "Carla", "Diego", "Eduarda", "Felipe", "Gabriela", "Henrique", "Isabela", "João",
        "Karina", "Lucas", "Mariana", "Nicolas", "Olívia", "Pedro", "Rafaela", "Samuel", "Tatiane", "Vinícius",
        "Larissa", "Gustavo", "Beatriz", "Rodrigo", "Juliana", "Matheus", "Camila", "Thiago", "Letícia", "André"
    ];

    public static readonly string[] Sobrenomes =
    [
        "Almeida", "Barbosa", "Cardoso", "Duarte", "Esteves", "Ferreira", "Gomes", "Hoffmann", "Lima", "Martins",
        "Nogueira", "Oliveira", "Pereira", "Queiroz", "Ribeiro", "Santos", "Teixeira", "Vieira", "Moreira", "Rocha"
    ];

    public static readonly string[] Observacoes =
    [
        "Prefere máquina 2 nas laterais.", "Alergia a produtos com amônia.", "Gosta de conversar pouco.",
        "Sempre pede café.", "Pele sensível: usar loção sem álcool.", "Prefere horário depois do almoço."
    ];

    public static readonly (string Nome, string Cor, decimal Comissao)[] Profissionais =
    [
        ("Rafael Lima", "#2563EB", 45), ("Camila Souza", "#DB2777", 45), ("Marcos Vieira", "#059669", 40), ("Juliana Prado", "#D97706", 40)
    ];

    public static readonly (string Nome, decimal Preco)[] Produtos =
    [
        ("Pomada modeladora", 45m), ("Shampoo para barba", 38m), ("Óleo para barba", 42m), ("Cera matte", 40m), ("Pente de madeira", 25m)
    ];

    public static readonly (string Nome, decimal Preco, int Duracao, string Descricao)[] Servicos =
    [
        ("Corte masculino", 45m, 30, "Corte na tesoura ou máquina, com lavagem."),
        ("Barba completa", 35m, 30, "Toalha quente, navalha e hidratação."),
        ("Corte + barba", 70m, 60, "Combo com desconto."),
        ("Pezinho", 15m, 15, "Acabamento entre um corte e outro."),
        ("Sobrancelha", 20m, 15, "Na navalha ou pinça."),
        ("Corte infantil", 40m, 30, "Até 12 anos."),
        ("Luzes", 120m, 90, "Inclui tonalizante."),
        ("Hidratação capilar", 50m, 30, "Máscara e massagem.")
    ];
}
