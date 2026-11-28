# Relatório de validação

Validação em **28/11/2026**, com execução real em GitHub Actions. A pontuação é definida pelo professor; a matriz documenta a cobertura dos critérios do PDF.

## Resultados comprovados

Execução aprovada: [Actions 46153864587](https://github.com/matheuscorreiafranca/CBTSWE2_P2/actions/runs/46153864587), commit `5a882f9e459ca23852eeff83e95a2744ba58121d`.

| Verificação | Resultado |
| --- | --- |
| Solução .NET completa, Windows, Release, warnings como erros | Aprovada, API + WPF + testes |
| Build local .NET | Aprovado, 0 erros e 0 avisos |
| React / TypeScript / Vite — build local e CI | Aprovado |
| xUnit + API + SQLite real isolado | **7 testes executados, 7 aprovados, 0 ignorados** |
| Navegador Chromium + API real | **15 verificações aprovadas**, sem erros JavaScript |
| WPF + API real no Windows | **7 verificações aprovadas**, com renderização das janelas reais |
| Migration InitialCreate | Gerada pelo EF Core, aplicada e versionada com snapshot |
| Dependências npm do Website | Auditoria local sem vulnerabilidades na execução |
| MP4 de apresentação | 123 segundos, H.264, 1440 × 960, decodificado integralmente sem erros pelo FFmpeg |
| Script PowerShell | Sintaxe verificada com o parser do PowerShell |

Os relatórios brutos estão em `docs/evidence`, e a execução do Actions disponibiliza os artefatos completos com logs.

## Integração da API

1. Rotas protegidas rejeitam anônimos, token inválido e credenciais incorretas.
2. CRUD completo de Usuário, filtro, hash persistido e unicidade do Nome.
3. CRUD completo de Produto, tentativa de forjar autoria, edição por segundo usuário e alteração de status preservando criador.
4. Inativação rejeita token já emitido e novo login; reativação permite autenticar novamente.
5. Validações 400, recursos inexistentes 404 e proteções de conflito 409.
6. Chaves estrangeiras preservam auditoria; outro DbContext lê o mesmo arquivo SQLite e confirma persistência e migrations.
7. Swagger contém os dois recursos CRUD e esquema Bearer.

## Percurso real do Website

Login inválido/ativo, cadastro de quatro produtos, listagem, edição de preço, inativação/reativação, pesquisa, filtro, consulta individual, confirmação/exclusão, edição de status por outro usuário, criador original preservado, token revogado após inativação, novo login de inativo bloqueado, captura mobile, Swagger e leitura direta do esquema SQLite real.

## Percurso real do Desktop

Login de admin pela API, cadastro de usuário, consulta na tabela, renderização do formulário, edição com senha preservada, pesquisa/filtro, inativação com rejeição de login, reativação e exclusão. O modo de evidência automatiza o cliente HTTP e a atualização das janelas; não simula cliques humanos em todos os controles. O fluxo normal inclui confirmação de exclusão via MessageBox e consome os mesmos endpoints.

## Limites do ambiente e pendências

- A política de Controle de Aplicativo do Windows local bloqueia executáveis/DLLs recém-compilados e a biblioteca libcurl do Git. Por isso, a execução integrada foi realizada em runners Linux/Windows do GitHub Actions. Nenhuma política de segurança foi desativada. Os builds locais passaram.
- A comunicação com GitHub usou a autenticação existente do GitHub CLI e a Git Data API, preservando o histórico inicial do repositório.
- As capturas e o vídeo apresentam dados criados pela automação através da API real; esses produtos não são seeds da aplicação entregue.
- O WPF requer Windows. O Website e a API podem executar em outros sistemas.
- `float` foi mantido conforme o PDF e possui as limitações de precisão desse tipo.
- Não há pendências funcionais conhecidas nos fluxos cobertos. O PDF não exige implantação pública, perfis administrativos, estoque, upload de imagens ou relatórios financeiros; esses recursos não foram acrescentados.
