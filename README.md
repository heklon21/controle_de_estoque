# Controle de Estoque

Aplicação em Blazor Server para cadastrar insumos e categorias, controlar quantidades e registrar movimentações de estoque, com persistência em PostgreSQL.

Insumos novos começam com quantidade zero. Registre entradas e saídas em **Movimentações de estoque** e acompanhe os saldos em **Estoque Total**.

O dashboard mostra a previsão do tempo de Londrina, PR, com dados atuais e dos próximos 5 dias. É possível buscar outra cidade pelo nome.

## Tecnologias

- .NET 8 / Blazor Server (componentes interativos no servidor)
- Entity Framework Core 8 com o provedor `Npgsql.EntityFrameworkCore.PostgreSQL`
- PostgreSQL local

## Executar

Requisitos:

- SDK do .NET 8
- PostgreSQL em `localhost:5432`

No computador local, a conexão fica em `appsettings.Local.json`, arquivo ignorado pelo Git. Ele já está configurado para o PostgreSQL local. Se precisar recriá-lo, use este formato:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=controle_de_estoque;Username=postgres;Password=SUA_SENHA"
  }
}
```

No servidor, configure `ConnectionStrings__Default` como secret/variável de ambiente do próprio servidor. Variáveis de ambiente têm precedência sobre os arquivos JSON; `appsettings.Local.json` só é carregado no ambiente `Development`.

Depois, na pasta do projeto:

```bash
dotnet run
```

Na primeira execucao, a aplicacao aplica automaticamente as migrations no banco informado pela connection string. O banco PostgreSQL precisa existir antes da inicializacao. A URL local depende do perfil de execucao ou da opcao `--urls`.

## Banco de dados

Tabelas criadas pelas migrations:

| Tabela | Conteúdo |
| --- | --- |
| `categorias` | Categorias dos insumos (nome único) |
| `insumos` | Insumos com categoria, valor unitário e quantidade em estoque |
| `movimentacoes` | Cabeçalho das entradas e saídas (data, tipo, motivo, observação) |
| `movimentacao_itens` | Itens de cada movimentação, com nome e valor no momento do registro |
| `entregadores` | Entregadores cadastrados para a escala (nome único) |
| `escala_entregas` | Escala de entregadores por data e turno |
| `agenda_itens` | Reuniões e tarefas da agenda, com horário, observações e participantes |

O histórico de movimentações é preservado mesmo quando um insumo é removido do cadastro.

A agenda (escala de entregadores, reuniões e tarefas) também é persistida no PostgreSQL. Na primeira carga, se as tabelas da agenda estiverem vazias, a aplicação importa automaticamente os dados antigos que estavam no `localStorage` do navegador e depois limpa essas chaves.

## Previsão do tempo

Os dados vêm da [Open-Meteo](https://open-meteo.com/), uma API gratuita que não exige chave nem cadastro:

- `https://api.open-meteo.com/v1/forecast` — condições atuais e previsão de 5 dias.
- `https://geocoding-api.open-meteo.com/v1/search` — busca de cidade por nome.

A aplicação usa Londrina, PR como padrão e permite trocar a cidade pelo campo de busca. A consulta é feita pelo servidor com `HttpClient` (timeout de 10 segundos); se a internet ou a API falharem, o painel mostra uma mensagem de erro sem derrubar a página.

## Migrations

Para criar uma nova migration após alterar o modelo:

```bash
dotnet ef migrations add NomeDaMigration --output-dir Data/Migrations
```

## Observações

- O arquivo `NuGet.config` local aponta apenas para o `nuget.org`, porque o feed privado configurado na máquina exige autenticação e bloqueava o restore.
- A aplicação é servida apenas por HTTP neste ambiente local; não há redirecionamento HTTPS configurado.

## Rotas de suporte e login

- `GET /health` retorna `{"status":"ok"}` e exige login, como as outras rotas da aplicacao. Um monitor externo sem autenticacao nao conseguira consulta-la.
- `GET /login` exibe a tela de acesso; o formulario cria uma sessao por cookie apos validar as credenciais configuradas.
- `GET /logout` encerra a sessao.
- As paginas Blazor e os demais endpoints exigem autenticacao. O login tem validade de 8 horas e renovacao enquanto estiver em uso.

No ambiente local, o usuario temporario e `admin`; a senha configurada em `appsettings.Local.json` e `troque-esta-senha-local`. Altere-a antes de usar. No servidor, configure `Login__Username` e `Login__Password` como secrets/variaveis de ambiente.

A tela usa a logo e as cores do projeto. Os arquivos estaticos (CSS e imagens) continuam publicos para renderizar a pagina de login.