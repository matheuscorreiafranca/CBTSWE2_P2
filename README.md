<div align="center">

# catálogo.

### Pessoas, produtos e controle em um só ecossistema.

**Prova II · CBTSWE2 · ADS 671 · IFSP Campus Cubatão**

![.NET](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-TypeScript-149ECA?logo=react&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-EF_Core-003B57?logo=sqlite&logoColor=white)
![WPF](https://img.shields.io/badge/Desktop-WPF-235C43)
[![Validação integrada](https://github.com/matheuscorreiafranca/CBTSWE2_P2/actions/workflows/validate.yml/badge.svg)](https://github.com/matheuscorreiafranca/CBTSWE2_P2/actions/workflows/validate.yml)

[Executar](#execução-simplificada-windows) · [Demonstração](#vídeo-da-apresentação) · [Requisitos e pontuação](docs/RASTREABILIDADE.md) · [Testes](#validação)

</div>

![Website — catálogo de produtos](docs/images/web-dashboard-final.png)

## Autores

| Aluno | Prontuário |
| --- | --- |
| **Matheus Correia de França** | **cb3030318** |
| **Davi Leite Coelho** | **cb303142x** |

Professor Wellington Tuler Moraes · Instituto Federal de São Paulo, Campus Cubatão.

## A entrega

Aplicação completa composta por **API REST ASP.NET Core**, **Website React + TypeScript + Vite** e **Desktop C# WPF**. O Desktop gerencia usuários; o Website executa todas as operações de produtos. Ambos consomem a mesma API, que concentra as regras e persiste os dados em SQLite por meio do Entity Framework Core.

O [PDF de uma página](docs/CBTSWE2_Prova2.pdf) foi lido integralmente. A [matriz de rastreabilidade](docs/RASTREABILIDADE.md) associa cada campo, operação e observação do enunciado à implementação e à evidência correspondente.

| Critério do PDF | Pontos | Implementação |
| --- | ---: | --- |
| Banco de dados | 1,0 | Usuário e Produto com tipos exigidos e duas FKs de autoria |
| API REST | 4,0 | CRUD de ambos, autenticação, validação, status e Swagger |
| Aplicação Desktop | 2,5 | Gestão de usuários em WPF consumindo a API |
| Website | 2,5 | Gestão de produtos com acesso exclusivo a usuários ativos |
| **Total previsto no enunciado** | **10,0** | A avaliação e atribuição da nota cabem ao professor |

## Funcionalidades

- Login com JWT e senha protegida com PBKDF2, salt individual e o hasher do ASP.NET Core Identity.
- Usuários: cadastrar, listar, pesquisar, consultar, editar, excluir, ativar e inativar no Desktop.
- Produtos: cadastrar, listar, consultar detalhes, editar, excluir, ativar e inativar no Website.
- Pesquisa e filtros por status, indicadores, formulários, confirmação de exclusão e feedback de carregamento, erro e sucesso.
- Layout responsivo para celular, tablet e computador no Website.
- `IdUsuarioCadastro` definido automaticamente pelo JWT e preservado nas alterações.
- `IdUsuarioUpdate` atualizado automaticamente no PUT e no PATCH de status.
- Usuário inativo não autentica. Seus tokens existentes também são rejeitados em toda requisição à API.
- Senhas nunca são retornadas pela API. DTOs de produto não aceitam autoria fornecida pelo cliente.
- Usuário vinculado a produtos não é excluído: a API retorna 409 para preservar os vínculos e permite inativação.
- Proteção contra exclusão/inativação da própria conta na mesma sessão; outro usuário ativo pode realizar essas operações.
- Persistência real, migration versionada e bootstrap idempotente de uma conta inicial. Produtos são cadastrados pelo usuário; não há mocks.

## Interfaces

### Acesso seguro

![Login do Website](docs/images/web-login.png)

### Cadastro e edição de produtos

![Formulário de produto](docs/images/web-form.png)

### Gestão de usuários no Desktop

![WPF — usuários](docs/images/desktop-users.png)

![WPF — formulário](docs/images/desktop-form.png)

### Auditoria e acesso

![Segundo usuário altera produto preservando o criador](docs/images/web-audit.png)

![Login de usuário inativo é bloqueado](docs/images/web-blocked.png)

<details>
<summary>Mais capturas: banco, API, filtros, exclusão e mobile</summary>

![Esquema consultado do SQLite real](docs/images/database.png)
![Swagger](docs/images/swagger.png)
![Filtro por status](docs/images/web-filter.png)
![Confirmação de exclusão](docs/images/web-delete.png)
<img src="docs/images/web-mobile.png" width="390" alt="Website em tela de celular" />

</details>

## Execução simplificada (Windows)

Pré-requisitos: **Windows 10/11**, **.NET SDK 8**, **Node.js 22.12+ ou 24 LTS**, npm e Git. O WPF requer Windows; API e Website também executam em Linux/macOS.

```powershell
git clone https://github.com/matheuscorreiafranca/CBTSWE2_P2.git
cd CBTSWE2_P2
.\Start-Catalogo.ps1
```

Se a política local do PowerShell exigir, execute o script conforme a política autorizada pelo seu administrador. O script instala as dependências, compila os projetos, inicia a API e o Website, abre o navegador e o WPF. Mantenha o terminal aberto; pressione **Enter** para encerrar os processos iniciados por ele.

| Serviço | Endereço |
| --- | --- |
| Website | http://localhost:5173 |
| API | http://localhost:5080/api |
| Swagger | http://localhost:5080/swagger |
| Health check | http://localhost:5080/health |

**Credenciais de demonstração: `admin` / `Catalogo@2026`.** Criadas apenas quando o banco está sem usuários, em `Development`. Se alterar a senha ou inativar a conta por outra sessão, as credenciais iniciais não serão recriadas automaticamente.

Opções: `-NoDesktop` inicia apenas API/Web; `-NoBrowser` evita abrir o navegador; `-SkipBuild` reutiliza o build e as dependências já instaladas. O script verifica as portas e salva logs em `artifacts/logs`.

## Execução manual

Na raiz do repositório:

```powershell
dotnet restore Catalogo.sln
dotnet tool restore
dotnet build Catalogo.sln -c Release
```

Terminal 1 — API (na raiz, para que o SQLite fique em `./catalogo.db`):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet src/Catalogo.Api/bin/Release/net8.0/Catalogo.Api.dll --urls http://localhost:5080
```

Terminal 2 — Website:

```powershell
cd src/Catalogo.Web
npm ci
npm run dev
```

Terminal 3 — Desktop (na raiz):

```powershell
dotnet src/Catalogo.Desktop/bin/Release/net8.0-windows/Catalogo.Desktop.dll
```

O Desktop permite informar a URL da API na tela de login. O Website usa o proxy Vite `/api` → `http://localhost:5080`. Para outra API, defina `VITE_API_URL` antes do build; se usar outra origem de navegador, configure também CORS em `Program.cs`.

No Linux/macOS, compile apenas a API (`dotnet build src/Catalogo.Api -c Release`), inicie com `ASPNETCORE_ENVIRONMENT=Development dotnet ...`, e use os mesmos comandos npm. A solução completa contém WPF e é compilada em Windows.

### Banco e migrations

`Database.Migrate()` aplica automaticamente a migration ao iniciar a API. O caminho padrão do arquivo é relativo ao diretório de trabalho: mantenha a execução na raiz. O Desktop e o Website não abrem o banco; toda persistência passa pela API.

```powershell
dotnet ef database update --project src/Catalogo.Api
dotnet ef migrations add NomeDaAlteracao --project src/Catalogo.Api
```

Para fixar outro caminho, use `ConnectionStrings__Catalogo='Data Source=C:/caminho/catalogo.db'`. Não versione arquivos `.db` com informações locais.

### Configuração de autenticação

Em Development, a chave JWT é aleatória por processo e os tokens expiram em duas horas. Reiniciar a API exige novo login. Em outros ambientes, configure **`Jwt__Key` com pelo menos 32 bytes**. Para bootstrap fora de Development: `Seed__Enabled=true` e `Seed__Password` com uma senha própria. Não use credenciais de demonstração em ambiente público.

## Arquitetura

```mermaid
flowchart LR
    W[Website React + TypeScript] -->|HTTP / JWT| A[ASP.NET Core Web API]
    D[Desktop WPF C#] -->|HTTP / JWT| A
    A --> R[Validação, status e auditoria]
    R --> E[Entity Framework Core]
    E --> B[(SQLite)]
```

```text
src/
  Catalogo.Api/          Controllers, DTOs, entidades, DbContext e migrations
  Catalogo.Web/          React, TypeScript, Vite e CSS responsivo
  Catalogo.Desktop/      WPF, cliente HTTP e gestão de usuários
tests/Catalogo.Tests/    Integração HTTP com SQLite real isolado
tools/demo/             Capturas, testes de navegador e composição do vídeo
docs/                   Imagens, vídeo, matriz e relatório de validação
Start-Catalogo.ps1       Inicialização simplificada
Catalogo.sln            Solução .NET
```

### Modelo relacional

```mermaid
erDiagram
    Usuario ||--o{ Produto : cadastra
    Usuario ||--o{ Produto : altera
    Usuario {
        int Id PK
        string Nome UK
        string Senha "hash PBKDF2"
        boolean Status
    }
    Produto {
        int Id PK
        string Nome
        float Preco
        boolean Status
        int IdUsuarioCadastro FK
        int IdUsuarioUpdate FK
    }
```

O atributo `Preço` do enunciado é representado por `Preco` em C#/JSON. O tipo é `float` em C# e `REAL` no SQLite, conforme o PDF. O nome de usuário serve como login único; o PDF não exige perfis/permissões adicionais, e todos os usuários ativos autenticados têm acesso ao CRUD.

## API REST

| Método | Rota | Comportamento |
| --- | --- | --- |
| POST | `/api/auth/login` | Autentica Nome/Senha e retorna JWT, expiração e usuário |
| GET | `/api/auth/me` | Valida a sessão e retorna o usuário atual |
| GET | `/api/usuarios` | Lista, `?search=nome&status=true` opcionais |
| GET | `/api/usuarios/{id}` | Consulta individual, sem senha |
| POST | `/api/usuarios` | Cadastra Nome/Senha/Status |
| PUT | `/api/usuarios/{id}` | Atualiza; Senha nula preserva a anterior |
| PATCH | `/api/usuarios/{id}/status` | Ativa/inativa (`{"status":false}`) |
| DELETE | `/api/usuarios/{id}` | Exclui usuário sem vínculos |
| GET | `/api/produtos` | Lista, `?search=nome&status=true` opcionais |
| GET | `/api/produtos/{id}` | Detalha produto e responsáveis |
| POST | `/api/produtos` | Cadastra Nome/Preco/Status, atribui autoria |
| PUT | `/api/produtos/{id}` | Atualiza e registra último editor |
| PATCH | `/api/produtos/{id}/status` | Altera status e registra último editor |
| DELETE | `/api/produtos/{id}` | Exclusão definitiva |

Todos os recursos de usuários e produtos exigem `Authorization: Bearer <token>`. No Swagger, execute o login, copie o `token`, clique em **Authorize** e cole apenas seu valor.

Respostas: **200** consulta/login, **201 + Location** criação, **204** alteração/exclusão, **400** validação, **401** credenciais/token/usuário inativo, **404** inexistente e **409** nome duplicado ou exclusão/status conflitante. Falhas inesperadas recebem Problem Details sem detalhes internos.

## Validação

```powershell
dotnet build Catalogo.sln -c Release -warnaserror
dotnet test tests/Catalogo.Tests -c Release
cd src/Catalogo.Web
npm ci
npm run build
```

Os testes xUnit iniciam a API com `WebApplicationFactory`, aplicam migrations e usam um arquivo **SQLite real diferente para cada teste**, removido ao final. Cobrem CRUD dos dois recursos, filtros, hash, nome duplicado, autoria com dois usuários, tentativa de forjar IDs, status, integridade referencial, persistência, login, revogação de token e Swagger.

O workflow [Validate integrated solution](https://github.com/matheuscorreiafranca/CBTSWE2_P2/actions/workflows/validate.yml) valida API/Website em Ubuntu e compila a solução e captura WPF em Windows. O navegador automatizado realiza operações contra a API real. O modo opt-in `--evidence` do Desktop executa operações reais e renderiza as próprias janelas WPF; no uso normal ele não é executado. Os artefatos da CI incluem relatórios, capturas e logs.

Resultados e limites estão em [docs/VALIDACAO.md](docs/VALIDACAO.md).

## Vídeo da apresentação

[**▶ Abrir apresentação MP4 — os quatro critérios da Prova II**](docs/video/Catalogo-ProvaII.mp4)

A apresentação tem **2 minutos e 3 segundos (123 s)**, em **MP4 H.264, 1440 × 960**, com legendas. Percorre banco (1,0), API (4,0), Desktop (2,5), Website (2,5), auditoria e bloqueio de usuários inativos. As imagens são capturadas das aplicações reais; os registros utilizados são criados e alterados através da API. Autoria e prontuários aparecem na apresentação.

[**▶ Gravação contínua do Website em funcionamento — MP4, 42 segundos**](docs/video/Website-percurso-completo.mp4): acompanhe as interações reais de login, cadastro, edição, pesquisa, status, exclusão e bloqueio por inativação, sem cortes.

O roteiro está em [docs/DEMONSTRACAO.md](docs/DEMONSTRACAO.md). Para repetir as capturas em um banco de demonstração vazio: inicie API/Web, execute `npm ci --prefix tools/demo` e `node tools/demo/record.cjs`; em Windows execute o Desktop com `--evidence docs/images`. Use uma instância separada para não interferir nos seus dados.

## Demonstração para avaliação

1. **Banco — 1,0:** mostre `Models.cs`, a migration e o arquivo SQLite criado na execução. Destaque campos, tipos e as duas FKs para Usuário.
2. **API — 4,0:** abra Swagger, faça login e autorize o JWT. Demonstre CRUD de Usuário/Produto, validação e respostas HTTP. Execute os testes de integração.
3. **Desktop — 2,5:** entre com admin, cadastre outro usuário, pesquise, filtre, edite, inative, reative e exclua um usuário sem vínculos.
4. **Website — 2,5:** entre com usuário ativo e demonstre cadastro, detalhe, edição, filtros, status e exclusão de produtos. Com outro usuário, altere um produto e mostre criador preservado/último editor atualizado. Inative esse usuário pelo Desktop e tente continuar ou entrar novamente no Website.

## Origem e licença

O projeto anterior `CBTSWE2_TP04` foi analisado e preservado em sua pasta e repositório originais. A Prova II é uma solução independente no repositório `CBTSWE2_P2`. Licença [MIT](LICENSE), preservando a licença inicial deste repositório.
