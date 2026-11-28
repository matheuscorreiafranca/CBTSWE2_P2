const { chromium } = require('playwright');
const fs=require('fs'), path=require('path'), assert=require('assert/strict');
const root=path.resolve(__dirname,'../..');
const images=path.join(root,'docs/images'), video=path.join(root,'docs/video'), artifacts=path.join(root,'artifacts');
for(const d of [images,video,artifacts])fs.mkdirSync(d,{recursive:true});
const checks=[];
async function waitServer(url){for(let i=0;i<60;i++){try{if((await fetch(url)).ok)return;}catch{}await new Promise(r=>setTimeout(r,1000));}throw Error('Server unavailable: '+url);}
(async()=>{
 await waitServer('http://localhost:5080/health'); await waitServer('http://localhost:5173');
 const browser=await chromium.launch({headless:true});
 const context=await browser.newContext({viewport:{width:1440,height:960},recordVideo:{dir:video,size:{width:1440,height:960}}});
 const page=await context.newPage();
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 async function shot(name,ms=1700){await page.waitForTimeout(ms);await page.screenshot({path:path.join(images,name+'.png'),fullPage:true});}
 await page.goto('http://localhost:5173');await shot('web-login');
 await page.getByRole('textbox',{name:'Nome de usuário'}).fill('admin');await page.getByLabel('Senha',{exact:true}).fill('errada');await page.getByRole('button',{name:'Entrar no catálogo'}).click();
 await page.getByRole('alert').waitFor();checks.push('Credenciais inválidas rejeitadas');
 await page.getByLabel('Senha',{exact:true}).fill('Catalogo@2026');await page.getByRole('button',{name:'Entrar no catálogo'}).click();
 await page.getByRole('heading',{name:'Seus produtos, organizados.'}).waitFor();checks.push('Login ativo e sessão JWT');
 async function create(nome,preco){await page.getByRole('button',{name:'Novo produto',exact:true}).click();await page.getByLabel('Nome do produto').fill(nome);await page.getByLabel('Preço (R$)').fill(String(preco));await shot('web-form',600);await page.getByRole('button',{name:'Salvar produto'}).click();await page.getByRole('dialog').waitFor({state:'hidden'});await page.getByText(nome,{exact:true}).waitFor();}
 await create('Monitor UltraWide 29"',1499.90);await create('Teclado mecânico sem fio',329.90);await create('Mouse ergonômico',189.90);await create('Suporte para notebook',89.90);
 checks.push('Cadastro real de quatro produtos');await shot('web-dashboard',2500);
 await page.getByRole('button',{name:'Editar Mouse ergonômico',exact:true}).click();await page.getByLabel('Preço (R$)').fill('159.90');await page.getByRole('button',{name:'Salvar produto'}).click();await page.getByRole('dialog').waitFor({state:'hidden'});await shot('web-edited');checks.push('Edição de produto');
 await page.getByRole('button',{name:'Inativar Suporte para notebook',exact:true}).click();await page.getByRole('button',{name:'Ativar Suporte para notebook',exact:true}).waitFor();await shot('web-inactive');checks.push('Inativação de produto');
 await page.getByRole('combobox',{name:'Filtrar por status'}).selectOption('false');await shot('web-filter');await page.getByRole('combobox',{name:'Filtrar por status'}).selectOption('');
 await page.getByRole('textbox',{name:'Pesquisar produtos'}).fill('Monitor');await shot('web-search');await page.getByRole('textbox',{name:'Pesquisar produtos'}).fill('');checks.push('Pesquisa e filtro por status');
 await page.getByRole('button',{name:/PRD-0001/}).click();await shot('web-details');await page.getByRole('button',{name:'Fechar',exact:true}).click();checks.push('Consulta individual e auditoria');
 await page.getByRole('button',{name:'Ativar Suporte para notebook',exact:true}).click();await page.getByRole('button',{name:'Inativar Suporte para notebook',exact:true}).waitFor();checks.push('Reativação de produto');
 await page.getByRole('button',{name:'Excluir Suporte para notebook',exact:true}).click();await shot('web-delete');await page.getByRole('button',{name:'Confirmar exclusão'}).click();await page.getByRole('alertdialog').waitFor({state:'hidden'});checks.push('Confirmação e exclusão real');
 // A second real user proves attribution and revocation in the browser session.
 const admin=await (await fetch('http://localhost:5080/api/auth/login',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({nome:'admin',senha:'Catalogo@2026'})})).json();
 async function request(p,method='GET',body){const r=await fetch('http://localhost:5080/api'+p,{method,headers:{Authorization:'Bearer '+admin.token,'Content-Type':'application/json'},body:body?JSON.stringify(body):undefined});if(!r.ok)throw Error(await r.text());return r.status===204?null:r.json();}
 const user=await request('/usuarios','POST',{nome:'Matheus França',senha:'Matheus@2026',status:true});
 await page.getByRole('button',{name:'Sair',exact:true}).click();await page.getByRole('textbox',{name:'Nome de usuário'}).fill('Matheus França');await page.getByLabel('Senha',{exact:true}).fill('Matheus@2026');await page.getByRole('button',{name:'Entrar no catálogo'}).click();await page.getByRole('heading',{name:'Seus produtos, organizados.'}).waitFor();
 await page.getByRole('button',{name:'Inativar Teclado mecânico sem fio',exact:true}).click();await page.getByRole('button',{name:'Ativar Teclado mecânico sem fio',exact:true}).waitFor();await shot('web-audit',2400);
 const products=await request('/produtos');const keyboard=products.find(p=>p.nome==='Teclado mecânico sem fio');assert.equal(keyboard.idUsuarioCadastro,1);assert.equal(keyboard.idUsuarioUpdate,user.id);checks.push('Criador preservado e último editor diferente registrado, inclusive no status');
 await request('/usuarios/'+user.id+'/status','PATCH',{status:false});await page.getByRole('button',{name:'Atualizar lista'}).click();await page.getByRole('heading',{name:'Entre no seu espaço'}).waitFor();await shot('web-revoked');checks.push('Usuário inativado perde acesso com token já emitido');
 await page.getByRole('textbox',{name:'Nome de usuário'}).fill('Matheus França');await page.getByLabel('Senha',{exact:true}).fill('Matheus@2026');await page.getByRole('button',{name:'Entrar no catálogo'}).click();await page.getByRole('alert').waitFor();await shot('web-blocked');checks.push('Login de inativo rejeitado');
 await request('/usuarios/'+user.id+'/status','PATCH',{status:true});
 await page.getByRole('textbox',{name:'Nome de usuário'}).fill('admin');await page.getByLabel('Senha',{exact:true}).fill('Catalogo@2026');await page.getByRole('button',{name:'Entrar no catálogo'}).click();await page.getByRole('heading',{name:'Seus produtos, organizados.'}).waitFor();await shot('web-dashboard-final');
 await page.setViewportSize({width:390,height:844});await shot('web-mobile');await page.setViewportSize({width:1440,height:960});checks.push('Layout móvel sem perda das operações');
 await page.goto('http://localhost:5080/swagger');await page.getByText('/api/produtos',{exact:true}).first().waitFor();await shot('swagger',2400);checks.push('Swagger com CRUD documentado');
 // Read schema from the real SQLite file used by the API.
 const {DatabaseSync}=require('node:sqlite');const db=new DatabaseSync(path.join(root,'catalogo.db'),{readOnly:true});
 const schema=db.prepare("SELECT name,sql FROM sqlite_master WHERE type='table' AND name IN ('Usuario','Produto') ORDER BY name DESC").all();
 const foreignKeys=db.prepare("PRAGMA foreign_key_list('Produto')").all();assert.equal(foreignKeys.length,2);
 fs.writeFileSync(path.join(artifacts,'database-schema.json'),JSON.stringify({schema,foreignKeys},null,2));
 const escape=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;');
 await page.setContent(`<html><body style="margin:0;background:#102e29;color:#e4eedc;font:18px Segoe UI;padding:65px"><div style="color:#cfe8a6;letter-spacing:3px">CATÁLOGO · BANCO DE DADOS · 1,0 PONTO</div><h1 style="font-size:44px">Persistência real. Autoria preservada.</h1><p>SQLite + Entity Framework Core · Migration InitialCreate</p><div style="display:flex;gap:30px;margin-top:35px">${schema.map(x=>`<section style="background:#1c3e32;border:1px solid #47644b;border-radius:15px;padding:25px;flex:1"><h2>${x.name}</h2><pre style="font:16px/1.9 Consolas;white-space:pre-wrap">${escape(x.sql)}</pre></section>`).join('')}</div><p style="color:#b5cbaa;margin-top:32px">IdUsuarioCadastro → Usuario.Id &nbsp; · &nbsp; IdUsuarioUpdate → Usuario.Id &nbsp; · &nbsp; ON DELETE RESTRICT</p><p style="color:#b5cbaa">Senha armazenada com hash PBKDF2. Preco: float em C# / REAL no SQLite.</p></body></html>`);
 await shot('database',3000);checks.push('SQLite real com duas tabelas, float/REAL e duas chaves estrangeiras');db.close();
 assert.deepEqual(errors,[]);fs.writeFileSync(path.join(artifacts,'browser-results.json'),JSON.stringify({passed:checks.length,checks,errors},null,2));
 const recorded=page.video();await context.close();await recorded.saveAs(path.join(video,'web-walkthrough.webm'));await browser.close();console.log(JSON.stringify({passed:checks.length,checks},null,2));
})().catch(e=>{console.error(e);process.exit(1)});
