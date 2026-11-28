# Matriz de rastreabilidade — Prova II

Fonte: `CBTSWE2_Prova2.pdf`, página única, IFSP Campus Cubatão, CBTSWE2 – ADS 671, Professor Wellington Tuler Moraes. O PDF foi lido integralmente. A pontuação abaixo reproduz os quatro critérios; a atribuição da nota cabe ao professor.

| Requisito do PDF | Pontuação do critério | Implementação | Como demonstrar / evidência |
| --- | --- | --- | --- |
| Banco armazena Usuário e Produto | **1,0** | `src/Catalogo.Api/Models.cs`, migration `InitialCreate`, SQLite em arquivo | `database.png`, migration aplicada, teste `ForeignKeysPreserveAuditAndDatabaseActuallyPersists` |
| Usuário: Id int, Nome string, Senha string, Status boolean | Incluído em 1,0 | Entidade `Usuario`, tabela `Usuario`; Senha contém hash PBKDF2, não texto puro | Esquema real SQLite e teste de hash; respostas nunca expõem Senha |
| Produto: Id int, Nome string, Preço float, Status boolean | Incluído em 1,0 | Entidade `Produto`, propriedade C# `float Preco` → coluna SQLite REAL; JSON `preco` | Migration e schema. `Preco` é a grafia sem acento do atributo Preço do enunciado |
| Produto: IdUsuarioCadastro int, IdUsuarioUpdate int | Incluído em 1,0 | Duas FKs para `Usuario.Id`, exclusão restrita | Schema e resposta `GET /api/produtos/{id}` |
| API contém todos os métodos CRUD de Usuário | **4,0** (com Produto) | `UsuariosController`: GET coleção, GET id, POST, PUT, DELETE; PATCH status | Swagger, teste `UserCrudFiltersHashAndUniqueName` |
| API contém todos os métodos CRUD de Produto | Incluído em 4,0 | `ProdutosController`: GET coleção, GET id, POST, PUT, DELETE; PATCH status | Swagger, teste `ProductCrudAuditsDifferentUserAndStatusPreservesCreator`, gravação do Website |
| Gestão de usuários através de Desktop | **2,5** | `src/Catalogo.Desktop`: WPF com login, tabela, consulta, pesquisa, filtro, cadastro, edição, exclusão, ativação/inativação | Capturas `desktop-*.png`; execução com a mesma API e banco do Website |
| Todas as operações de Produto através de Website | **2,5** | `src/Catalogo.Web`: React + TypeScript + Vite; cadastro, listagem, detalhe, edição, exclusão e status | Capturas `web-*.png`, execução automatizada de navegador contra a API real |
| Apenas usuário com acesso à aplicação pode usar Website | Incluído em 2,5 | Login JWT, `[Authorize]`, consulta de status atual no banco em cada requisição | Testes de anônimo, token inválido, credenciais e inativação; screenshots de bloqueio |
| Registrar usuário que cadastrou Produto | Observação obrigatória | POST atribui `IdUsuarioCadastro` e `IdUsuarioUpdate` ao Id do JWT | Teste tenta enviar IDs falsos; API usa a identidade autenticada |
| Registrar usuário que alterou Produto, inclusive status | Observação obrigatória | PUT e PATCH atribuem `IdUsuarioUpdate`; criador é preservado | Segundo usuário altera status; `web-audit.png`; teste com dois usuários |
| **Total** | **10,0 pontos** | Banco + API + Desktop + Website | Vídeo, README, testes e instruções de demonstração |

## Requisitos complementares do pedido

| Requisito | Implementação / validação |
| --- | --- |
| Senhas seguras | `PasswordHasher<Usuario>` do ASP.NET Core Identity, PBKDF2, salt aleatório; senha não serializada |
| Regras centralizadas | Validações, status, auditoria e vínculos são decididos pelos controllers e EF; interfaces enviam dados e exibem resultados |
| Mesmo banco e API | Clientes apontam para `localhost:5080`; somente a API abre `catalogo.db` |
| Persistência sem mocks | EF Core SQLite; integração usa arquivos SQLite temporários isolados; demonstração grava registros reais |
| Seed | Bootstrap idempotente `admin`, somente com banco sem usuários em Development ou Seed habilitado; nenhum produto fixo |
| Validação e exceções | DataAnnotations, checks de nome/preço finito, conflitos 409, 400/401/404/201/204, Problem Details, handler global sem stack trace |
| Interfaces e UX | Pesquisa e status, feedback, estados de espera, confirmação de exclusão, layout móvel no Website |
| Proteção da auditoria | Exclusão de usuário vinculado retorna 409 e sugere inativação; própria conta não pode ser excluída/inativada pela mesma sessão |
| JWT | Validação de assinatura, emissor, audiência, expiração e usuário ativo; token do Web em sessionStorage, Desktop em memória |
| Build e testes | GitHub Actions: .NET/integração/React no Linux, solução e evidência WPF no Windows |
| Entrega | README com imagens e autoria, script PowerShell, vídeo MP4 superior a 30 segundos e repositório GitHub |

## Convenções e limites explícitos

- O PDF não estabelece perfis de administrador. Qualquer usuário ativo autenticado pode consumir o CRUD; a gestão de usuários é oferecida no Desktop.
- `Nome` é o identificador de login, único sem distinguir maiúsculas de minúsculas ASCII (collation SQLite NOCASE). Não foi introduzido atributo de e-mail/login diferente do PDF.
- `Preco` utiliza `float` por exigência expressa do PDF. Esse tipo tem precisão binária limitada. A interface exibe BRL com duas casas.
- Em criação, o último editor também é o criador: os dois campos inteiros obrigatórios ficam válidos desde o primeiro registro.
- Exclusão de produtos é definitiva, com confirmação; o PDF não exige trilha histórica de registros já excluídos.
