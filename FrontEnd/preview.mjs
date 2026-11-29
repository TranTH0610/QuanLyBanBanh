import http from 'node:http';
import {readFile,stat} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';
import path from 'node:path';

const root=fileURLToPath(new URL('./',import.meta.url));
const types={'.html':'text/html; charset=utf-8','.css':'text/css; charset=utf-8','.js':'text/javascript; charset=utf-8','.jpg':'image/jpeg','.png':'image/png','.woff2':'font/woff2','.woff':'font/woff','.svg':'image/svg+xml'};
const server=http.createServer(async(req,res)=>{
 try{
  const url=new URL(req.url,'http://localhost');
  if(url.pathname==='/'){res.writeHead(302,{Location:'/Web/'});res.end();return}
  const decoded=decodeURIComponent(url.pathname);
  let file=path.resolve(root,'.'+decoded);
  const relative=path.relative(root,file);
  if(relative.startsWith('..')||path.isAbsolute(relative)||relative.split(/[\\/]/).some(p=>p.startsWith('.'))){res.writeHead(403);res.end('Forbidden');return}
  if((await stat(file)).isDirectory())file=path.join(file,'index.html');
  const ext=path.extname(file);if(!types[ext]){res.writeHead(403);res.end('Unsupported file');return}
  const body=await readFile(file);res.writeHead(200,{'Content-Type':types[ext],'Cache-Control':'no-cache','X-Content-Type-Options':'nosniff'});res.end(body);
 }catch{res.writeHead(404,{'Content-Type':'text/plain; charset=utf-8'});res.end('Không tìm thấy trang.')} 
});
server.listen(4173,'127.0.0.1',()=>console.log('LÒ VI SÓNG preview: http://127.0.0.1:4173/Web/\nDesktop design: http://127.0.0.1:4173/Desktop/\nPress Ctrl+C to stop.'));
server.on('error',e=>{console.error(e.code==='EADDRINUSE'?'Cổng 4173 đang được sử dụng. Hãy đóng bản preview cũ trước.':e.message);process.exitCode=1});
