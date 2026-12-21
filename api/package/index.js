export default async function handler(req,res){
 res.setHeader("Cache-Control","no-store");
 if(req.method!=="POST"){res.setHeader("Allow","POST");return res.status(405).json({authorized:false,error:"Method not allowed"});}
 const {SUPABASE_URL,SUPABASE_ANON_KEY,SUPABASE_SERVICE_ROLE_KEY}=process.env;
 if(!SUPABASE_URL||!SUPABASE_ANON_KEY||!SUPABASE_SERVICE_ROLE_KEY)return res.status(500).json({authorized:false,error:"Package service is not configured"});
 const {licenseKey,applicationId,deviceId,deviceName=""}=req.body||{};
 if(typeof licenseKey!=="string"||licenseKey.length>200||typeof applicationId!=="string"||typeof deviceId!=="string"||deviceId.length<16||deviceId.length>128)return res.status(400).json({authorized:false,error:"Invalid request"});
 try{
  const supabaseUrl=new URL(SUPABASE_URL);
  if(supabaseUrl.protocol!=="https:")return res.status(500).json({authorized:false,error:"Supabase URL must use HTTPS"});
  const base=SUPABASE_URL.replace(/\/$/,"");
  const check=await fetch(`${base}/rest/v1/rpc/novex_verify_app_license`,{method:"POST",headers:{"Content-Type":"application/json",apikey:SUPABASE_ANON_KEY,Authorization:`Bearer ${SUPABASE_ANON_KEY}`},body:JSON.stringify({p_key:licenseKey.trim(),p_app_id:applicationId,p_device_id:deviceId,p_device_name:String(deviceName).slice(0,160)})});
  if(!check.ok)return res.status(502).json({authorized:false,error:"License database unavailable"});
  const result=await check.json();
  if(result?.valid!==true)return res.status(403).json({authorized:false,reason:result?.reason||"license_invalid"});
  const row=await fetch(`${base}/rest/v1/novex_apps?id=eq.${encodeURIComponent(applicationId)}&published=eq.true&select=id,version,installer_url,executable,sha256`,{headers:{apikey:SUPABASE_SERVICE_ROLE_KEY,Authorization:`Bearer ${SUPABASE_SERVICE_ROLE_KEY}`}});
  if(!row.ok){
   const detail=(await row.text()).replace(/[\r\n\t]+/g," ").slice(0,320);
   return res.status(502).json({authorized:false,error:"Application lookup failed",databaseStatus:row.status,detail});
  }
  const apps=await row.json();if(!apps.length)return res.status(404).json({authorized:false,error:"Application not found"});
  const app=apps[0];
  if(typeof app.sha256!=="string"||! /^[a-f0-9]{64}$/i.test(app.sha256))return res.status(409).json({authorized:false,error:"Application package SHA-256 is missing or invalid"});
  let installerUrl=app.installer_url;
  if(typeof installerUrl==="string"&&installerUrl.startsWith("storage://")){
   const path=installerUrl.slice("storage://".length);
   if(!path||path.startsWith("/")||path.includes("\\\\")||path.split("/").some(part=>!part||part==="."||part===".."))
    return res.status(400).json({authorized:false,error:"Private package path is invalid"});
   const signed=await fetch(`${base}/storage/v1/object/sign/novex-installers/${path.split("/").map(encodeURIComponent).join("/")}`,{method:"POST",headers:{"Content-Type":"application/json",apikey:SUPABASE_SERVICE_ROLE_KEY,Authorization:`Bearer ${SUPABASE_SERVICE_ROLE_KEY}`},body:JSON.stringify({expiresIn:3600})});
   if(!signed.ok)return res.status(502).json({authorized:false,error:"Private package signing failed"});
   const payload=await signed.json();
   if(typeof payload.signedURL!=="string")return res.status(502).json({authorized:false,error:"Private package signing returned an invalid URL"});
   // Supabase returns signedURL as /object/sign/<bucket>/<path>; it is
   // relative to /storage/v1, not to the project root.
   let signedUri;
   if (/^https:\/\//i.test(payload.signedURL)) {
    signedUri=new URL(payload.signedURL);
   } else {
    const signedPath=payload.signedURL.startsWith("/storage/v1/")
     ? payload.signedURL
     : `/storage/v1${payload.signedURL.startsWith("/")?payload.signedURL:`/${payload.signedURL}`}`;
    signedUri=new URL(`${base}${signedPath}`);
   }
   if(signedUri.protocol!=="https:"||signedUri.origin!==supabaseUrl.origin)
    return res.status(502).json({authorized:false,error:"Private package signing returned an unsafe URL"});
   installerUrl=signedUri.toString();
  }
  let installerUri;
  try{installerUri=new URL(installerUrl);}catch{return res.status(400).json({authorized:false,error:"Installer URL is invalid"});}
  if(installerUri.protocol!=="https:"||installerUri.username||installerUri.password)return res.status(400).json({authorized:false,error:"Installer URL must be a credential-free HTTPS URL"});
  return res.status(200).json({authorized:true,installerUrl,version:app.version,executable:app.executable,sha256:app.sha256||""});
 }catch{return res.status(502).json({authorized:false,error:"Package service unavailable"});}
}
