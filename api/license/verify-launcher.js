export default async function handler(req, res) {
  res.setHeader("Cache-Control", "no-store");
  if (req.method !== "POST") {
    res.setHeader("Allow", "POST");
    return res.status(405).json({ valid: false, error: "Method not allowed" });
  }
  const { SUPABASE_URL, SUPABASE_ANON_KEY } = process.env;
  if (!SUPABASE_URL || !SUPABASE_ANON_KEY)
    return res.status(500).json({ valid: false, error: "License service is not configured" });
  const { licenseKey, deviceId, deviceName = "" } = req.body || {};
  if (typeof licenseKey !== "string" || !licenseKey.trim() || licenseKey.length > 200 ||
      typeof deviceId !== "string" || deviceId.length < 16 || deviceId.length > 128)
    return res.status(400).json({ valid: false, reason: "invalid_request" });
  try {
    const response = await fetch(`${SUPABASE_URL.replace(/\/$/, "")}/rest/v1/rpc/novex_verify_launcher_license`, {
      method: "POST",
      headers: { "Content-Type": "application/json", apikey: SUPABASE_ANON_KEY, Authorization: `Bearer ${SUPABASE_ANON_KEY}` },
      body: JSON.stringify({ p_key: licenseKey.trim(), p_device_id: deviceId, p_device_name: String(deviceName).slice(0, 160) })
    });
    if (!response.ok) return res.status(502).json({ valid: false, error: "License database unavailable" });
    return res.status(200).json(await response.json());
  } catch {
    return res.status(502).json({ valid: false, error: "License service unavailable" });
  }
}
