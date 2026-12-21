export default async function handler(req,res){
 res.setHeader("Cache-Control","no-store");
 if(req.method!=="GET")return res.status(405).json({error:"Method not allowed"});
 const {SUPABASE_URL,SUPABASE_ANON_KEY}=process.env;
 if(!SUPABASE_URL||!SUPABASE_ANON_KEY)return res.status(500).json({error:"Catalog service is not configured"});
 try{
  const r=await fetch(`${SUPABASE_URL.replace(/\/$/,"")}/rest/v1/rpc/novex_public_catalog`,{method:"POST",headers:{"Content-Type":"application/json",apikey:SUPABASE_ANON_KEY,Authorization:`Bearer ${SUPABASE_ANON_KEY}`},body:"{}"});
  if(!r.ok)return res.status(502).json({error:"Catalog database unavailable"});
  return res.status(200).json({applications:await r.json()});
 }catch{return res.status(502).json({error:"Catalog service unavailable"});}
}
