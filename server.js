import express from 'express';
import {spawn} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import path from 'node:path';
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
const app=express(), root=path.dirname(fileURLToPath(import.meta.url)), dir='/tmp/reels';
fs.mkdirSync(dir,{recursive:true}); app.use(express.json({limit:'8kb'})); app.use(express.static(path.join(root,'public')));
const jobs=new Map();
const valid=s=>{try{return ['facebook.com','www.facebook.com','m.facebook.com','fb.watch'].includes(new URL(s).hostname)}catch{return false}};
app.post('/api/download',(req,res)=>{
 const url=String(req.body?.url||'').trim(); if(!valid(url))return res.status(400).json({error:'Neplatný Facebook odkaz.'});
 if([...jobs.values()].filter(x=>x.status==='running').length>=2)return res.status(429).json({error:'Server právě stahuje dvě videa.'});
 const id=randomUUID(), job={status:'running',progress:'Připojuji se…',created:Date.now()}; jobs.set(id,job);
 const p=spawn('yt-dlp',['--no-playlist','-f','bv*+ba/b','--merge-output-format','mp4','-o',path.join(dir,id+'.%(ext)s'),'--newline',url]);
 let err=''; p.stderr.on('data',b=>{err=(err+b.toString()).slice(-4000); const m=b.toString().match(/\[download\].*/);if(m)job.progress=m[0].slice(0,100)});
 p.on('error',e=>{job.status='error';job.error=e.message});
 p.on('close',code=>{if(code!==0){job.status='error';job.error=/sign in|login/i.test(err)?'Facebook vyžaduje přihlášení. Hosting nemá přístup ke cookies Chromu.':'Stažení selhalo: video může být nedostupné nebo vyžadovat přihlášení.';return}
 const f=fs.readdirSync(dir).find(x=>x.startsWith(id+'.')&&!x.endsWith('.part'));if(!f){job.status='error';job.error='Soubor nebyl nalezen.';return}job.file=f;job.status='done';});
 res.json({id});
});
app.get('/api/status/:id',(req,res)=>{const j=jobs.get(req.params.id);if(!j)return res.sendStatus(404);res.json({status:j.status,progress:j.progress,error:j.error,download:j.status==='done'?'/api/file/'+req.params.id:null})});
app.get('/api/file/:id',(req,res)=>{const j=jobs.get(req.params.id);if(!j?.file)return res.sendStatus(404);res.download(path.join(dir,j.file),'facebook-reel.mp4')});
setInterval(()=>{for(const [id,j] of jobs)if(Date.now()-j.created>3600000){if(j.file)fs.rm(path.join(dir,j.file),{force:true},()=>{});jobs.delete(id)}},600000).unref();
app.listen(process.env.PORT||3000);