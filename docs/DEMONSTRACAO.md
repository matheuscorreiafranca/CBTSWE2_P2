# Roteiro de apresentação

**Matheus Correia de França — cb3030318**  
**Davi Leite Coelho — cb303142x**  
IFSP Campus Cubatão · CBTSWE2 – ADS 671 · Prova II

O MP4 apresenta capturas reais com legendas de cada requisito. A gravação bruta do navegador também é disponibilizada em `docs/video/web-walkthrough.webm`. As capturas WPF são renderizadas pelas próprias janelas do Desktop, enquanto consomem a API ASP.NET Core em execução no Windows.

| Etapa | Conteúdo demonstrado |
| --- | --- |
| Introdução | Projeto, disciplina, autores e prontuários |
| Banco — 1,0 | Tabelas reais Usuario/Produto, tipos e relacionamentos consultados no SQLite |
| API — 4,0 | Swagger com CRUD dos dois recursos, JWT e status |
| Desktop — 2,5 | Login, listagem, cadastro, formulário, edição, pesquisa, status e exclusão de usuários |
| Website — 2,5 | Login, catálogo, criação, edição, consulta, filtros, status e confirmação de exclusão |
| Regra de auditoria | Outro usuário modifica produto: criador original preservado e último editor registrado |
| Controle de acesso | Usuário inativado perde a sessão e não consegue autenticar novamente |
| Encerramento | Visão responsiva e identificação acadêmica |

Para demonstração ao vivo, use o script `Start-Catalogo.ps1`. Abra WPF e Website simultaneamente. Cadastre o segundo usuário no Desktop, entre com ele no Website e altere um produto criado por admin. Mostre os campos de autoria. No Desktop, inative o segundo usuário; no Website, clique em Atualizar lista para observar a rejeição imediata da API.
