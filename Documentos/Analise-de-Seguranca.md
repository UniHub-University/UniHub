# Análise de Segurança — UniHub

> Varredura de segurança feita antes da entrega final. Registra o que foi verificado,
> o que está sólido e os pontos a corrigir (cada um vira uma issue). Documento vivo:
> atualizar conforme os itens forem resolvidos.

## Resumo
A higiene de segurança do projeto está acima da média para um trabalho acadêmico.
Nenhuma vulnerabilidade crítica de escalonamento de privilégio, injeção ou vazamento
de segredo foi encontrada. Os ajustes abaixo são **hardening** (endurecimento), não
correção de falhas exploráveis — mas valem para a entrega final.

## ✓ Verificado e sólido
- **Segredos:** `appsettings.json` versionado só tem placeholders / valores vazios;
  segredos reais via env/user-secrets (Render). Inclui `GoogleAuth:ClientId`, lido
  da configuração e nunca commitado.
- **SQL Injection:** o acesso a dados é majoritariamente via EF LINQ (parametrizado).
  O decremento de estoque usa SQL via `ExecuteSqlInterpolatedAsync` — que é **SQL
  parametrizado** (os valores viajam como parâmetros, não concatenados na string),
  justamente para garantir a atomicidade (`UPDATE ... WHERE QuantidadeDisponivel >= qtd`)
  sem abrir brecha de injeção.
- **Escalonamento de privilégio (auto-promoção a Admin):** sem brecha. Usuário nasce
  `Aluno`; nenhum DTO de entrada aceita `Role`; nenhum endpoint seta role; JWT com
  role=Admin forjado é rejeitado (assinatura validada). Role só muda no banco (Neon).
- **IDOR / posse:** dono de recurso derivado do token, não de input.
- **Upload de imagem:** valida extensão **e** magic bytes (assinatura binária) + tamanho
  máximo — impede renomear arquivo arbitrário para `.jpg`.
- **Logging sensível:** `EnableSensitiveDataLogging` restrito a Development (LGPD).
- **JWT (token do UniHub):** assinatura/issuer/audience/lifetime validados; expiração
  configurável (120 min).
- **Login Google (id_token):** valida assinatura, expiração **e audiência** — o token
  só é aceito se foi emitido para este app (`ValidationSettings.Audience` conferido
  contra `GoogleAuth:ClientId`).
- **Swagger:** exposto **apenas em Development** (`if (app.Environment.IsDevelopment())`);
  em produção não há superfície de reconhecimento.
- **Tratamento global de exceção:** `UseExceptionHandler` em produção retorna erro
  genérico sem vazar stack trace (information disclosure).
- **Rate limiting:** política `"sensivel"` aplicada ao login e ao criar-denúncia,
  **particionada por cliente (IP)** — 20 req/30s por IP, lendo o IP real via
  `X-Forwarded-For` atrás de Cloudflare/Render.
- **DDoS (borda):** tráfego passa por Cloudflare (mitigação L3/L4 automática) + Render.

## 🟡 Pontos a corrigir (viram issues)

### S4 — DELETE /api/upload/imagem não verifica posse 🟡
`DELETE /api/upload/imagem?publicId=...` exige autenticação, mas **qualquer** usuário
autenticado pode remover **qualquer** imagem se souber o `publicId` (pendência
registrada no próprio código). O risco é contido: a remoção real de imagens acontece
pelo `VendedorService.AtualizarInfoAsync` quando a URL é trocada, e o endpoint não é
exposto amplamente na UI.
**Correção:** amarrar a remoção ao dono do recurso (ex.: só remover imagens cujo
`publicId` pertença a um produto/perfil do usuário autenticado), ou restringir o
endpoint a `Admin`.

## ○ Menor prioridade / consciente (registrado, não corrigir agora)
- **Camadas — acesso direto ao `DbContext`:** alguns serviços/controllers (ex.:
  `AuthService`) acessam o `AppDbContext` diretamente, em vez de passar por repositório.
  Não é uma falha de segurança, mas enfraquece a regra de dependência "só para dentro"
  da Clean Architecture. Endurecer = mover para repositórios. Dívida consciente.
- **Suspensão não derruba sessão ativa:** `IsActive` só é checado no login; usuário já
  logado segue com token válido até expirar. Mitigação rigorosa = middleware por
  requisição. Melhoria, não brecha.
- **`RequireHttpsMetadata = false`:** OK — TLS terminado na borda (Cloudflare/Render);
  app recebe HTTP interno. Confirmado como esperado.
- **Security headers (CSP, X-Frame-Options):** podem ser injetados na borda; não
  crítico para o escopo acadêmico.

## ✓ Corrigidos nesta entrega (antes marcados como pendentes)
- **S1 — Swagger em produção:** resolvido — `UseSwagger`/`UseSwaggerUI` sob
  `if (app.Environment.IsDevelopment())`.
- **S2 — Handler global de exceção:** resolvido — `UseExceptionHandler` em produção.
- **S3 — Rate limiting:** resolvido — e endurecido para particionar por IP (ver seção
  "Verificado e sólido").

## Resiliência / Rollback
- **Rollback de deploy:** o Render permite voltar a um deploy anterior (manual, pelo
  painel) — cada deploy vem de um commit da `main`. Procedimento a documentar no
  `DEPLOY.md`.
- **Rollback de dados:** EF Core é transacional por operação (falha em `SaveChanges`
  não commita); backup/restore é função do Neon (branching / point-in-time no plano pago).
- **DDoS:** defesa é de infraestrutura (Cloudflare + Render), não de código. Rate
  limiting protege contra abuso de endpoint, não contra ataque volumétrico.

## Encaminhamento
- S1, S2, S3 → **resolvidos** na entrega final (hardening da Sprint 5).
- S4 (DELETE upload sem posse) → issue aberta, trabalho futuro.
- Acesso direto ao `DbContext` → dívida técnica registrada (refactor para repositórios).
- Rollback do Render → documentar no `DEPLOY.md`.
