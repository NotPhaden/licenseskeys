export default async function handler(req, res) {
  res.setHeader("Cache-Control", "no-store");
  if (req.method !== "POST") {
    res.setHeader("Allow", "POST");
    return res.status(405).json({ valid: false, error: "Method not allowed" });
  }

  const { SUPABASE_URL, SUPABASE_ANON_KEY } = process.env;
  if (!SUPABASE_URL || !SUPABASE_ANON_KEY) {
    return res.status(500).json({ valid: false, error: "License service is not configured" });
  }

  const licenseKey = typeof req.body?.licenseKey === "string" ? req.body.licenseKey.trim() : "";
  if (!licenseKey || licenseKey.length > 200) {
    return res.status(400).json({ valid: false });
  }

  try {
    const upstream = await fetch(`${SUPABASE_URL.replace(/\/$/, "")}/rest/v1/rpc/novex_check_license`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        "apikey": SUPABASE_ANON_KEY,
        "Authorization": `Bearer ${SUPABASE_ANON_KEY}`
      },
      body: JSON.stringify({ p_key: licenseKey })
    });

    if (!upstream.ok) {
      return res.status(502).json({ valid: false, error: "License database unavailable" });
    }

    const valid = await upstream.json();
    return res.status(200).json({ valid: valid === true });
  } catch {
    return res.status(502).json({ valid: false, error: "License service unavailable" });
  }
}
