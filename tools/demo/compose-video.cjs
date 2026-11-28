// Compose a captioned MP4 presentation from screenshots of the running applications.
const fs=require('fs'),path=require('path'),{execFileSync}=require('child_process');
const root=path.resolve(__dirname,'../..'),ffmpeg=require('ffmpeg-static');
process.chdir(root);
const scenes=[
 ['intro',7,'Prova II | Matheus Correia de França (cb3030318) e Davi Leite Coelho (cb303142x)'],
 ['database',7,'Banco (1,0): SQLite real, Usuario e Produto, tipos e duas chaves estrangeiras.'],
 ['swagger',6,'API (4,0): CRUD de usuários e produtos, JWT, validação e documentação OpenAPI.'],
 ['desktop-login',5,'Desktop WPF (2,5): login de usuário ativo pela mesma API do Website.'],
 ['desktop-users',5,'Desktop: cadastro e consulta de usuários com persistência real.'],
 ['desktop-form',5,'Desktop: formulário de edição, senha opcional e controle de status.'],
 ['desktop-edited',4,'Desktop: usuário editado; senha anterior preservada quando não informada.'],
 ['desktop-filter',4,'Desktop: pesquisa por nome e filtro por status.'],
 ['desktop-inactive',5,'Desktop: inativação impede acesso às duas interfaces.'],
 ['desktop-active',4,'Desktop: reativação restaura a possibilidade de acesso.'],
 ['desktop-deleted',4,'Desktop: exclusão real de usuário sem vínculos; tabela sincronizada.'],
 ['web-login',4,'Website React (2,5): autenticação por nome e senha com JWT.'],
 ['web-dashboard',5,'Website: consulta do catálogo, indicadores e autoria de cada produto.'],
 ['web-form',5,'Website: cadastrar produto com nome, preço e status.'],
 ['web-edited',4,'Website: edição de produto e registro do usuário responsável.'],
 ['web-details',5,'Website: consulta individual com IdUsuarioCadastro e IdUsuarioUpdate.'],
 ['web-inactive',4,'Website: inativar produto também atualiza o responsável pela alteração.'],
 ['web-filter',4,'Website: filtrar produtos ativos ou inativos.'],
 ['web-search',4,'Website: pesquisar produtos por nome.'],
 ['web-delete',5,'Website: exclusão definitiva exige confirmação.'],
 ['web-audit',7,'Auditoria: admin criou; Matheus alterou. Criador original preservado.'],
 ['web-revoked',5,'Segurança: usuário inativado perde acesso mesmo com token já emitido.'],
 ['web-blocked',5,'Segurança: usuário inativo também não consegue fazer novo login.'],
 ['web-mobile',4,'Experiência responsiva: as operações continuam disponíveis no celular.'],
 ['intro',6,'IFSP Cubatão | CBTSWE2 - ADS 671 | Banco + API + Desktop + Website']
];
fs.mkdirSync('artifacts/video',{recursive:true});fs.mkdirSync('docs/video',{recursive:true});
const font=process.platform==='win32'?"C\\:/Windows/Fonts/segoeui.ttf":'/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';
for(let i=0;i<scenes.length;i++){
 const [name,duration,caption]=scenes[i],n=String(i).padStart(2,'0');
 const file=`docs/images/${name}.png`;if(!fs.existsSync(file))throw Error('Missing screenshot: '+file);
 fs.writeFileSync(`artifacts/video/caption-${n}.txt`,caption);
 execFileSync(ffmpeg,['-y','-loop','1','-i',file,'-vf',`scale=1440:870:force_original_aspect_ratio=decrease,pad=1440:960:(ow-iw)/2:75:color=0x102e29,drawtext=fontfile='${font}':textfile=artifacts/video/caption-${n}.txt:fontcolor=white:fontsize=21:x=28:y=23`, '-t',String(duration),'-r','24','-c:v','libx264','-preset','fast','-crf','23','-pix_fmt','yuv420p',`artifacts/video/scene-${n}.mp4`],{stdio:['ignore','ignore','pipe']});
 console.log(`${i+1}/${scenes.length}: ${name}`);
}
fs.writeFileSync('artifacts/video/concat.txt',scenes.map((_,i)=>`file 'scene-${String(i).padStart(2,'0')}.mp4'`).join('\n'));
const output='docs/video/Catalogo-ProvaII.mp4';
execFileSync(ffmpeg,['-y','-f','concat','-safe','0','-i','artifacts/video/concat.txt','-c','copy','-movflags','+faststart','-metadata','title=Catálogo - Prova II CBTSWE2','-metadata','artist=Matheus Correia de França (cb3030318); Davi Leite Coelho (cb303142x)',output],{stdio:['ignore','ignore','pipe']});
const seconds=scenes.reduce((s,x)=>s+x[1],0);
fs.writeFileSync('docs/video/metadata.json',JSON.stringify({file:output,seconds,codec:'H.264',resolution:'1440x960',presentation:'Capturas reais das aplicações em execução com legendas',authors:['Matheus Correia de França — cb3030318','Davi Leite Coelho — cb303142x']},null,2));
console.log(`MP4 created: ${seconds}s, ${fs.statSync(output).size} bytes`);
