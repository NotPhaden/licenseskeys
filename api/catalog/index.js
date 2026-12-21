export default async function handler(req, res) {
  res.setHeader("Cache-Control", "no-store");

  if (req.method !== "GET") {
    res.setHeader("Allow", "GET");
    return res.status(405).json({ error: "Method not allowed" });
  }

  const { SUPABASE_URL, SUPABASE_ANON_KEY } = process.env;
  if (!SUPABASE_URL || !SUPABASE_ANON_KEY) {
    return res.status(500).json({
      error: "Catalog service is not configured",
      setup: "Add SUPABASE_URL and SUPABASE_ANON_KEY in Vercel Environment Variables, then redeploy."
    });
  }

  let supabase;
  try {
    supabase = new URL(SUPABASE_URL);
    if (supabase.protocol !== "https:") throw new Error("HTTPS required");
  } catch {
    return res.status(500).json({ error: "SUPABASE_URL must be a valid HTTPS URL" });
  }

  try {
    const response = await fetch(
      `${SUPABASE_URL.replace(/\/$/, "")}/rest/v1/rpc/novex_public_catalog`,
      {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          apikey: SUPABASE_ANON_KEY,
          Authorization: `Bearer ${SUPABASE_ANON_KEY}`
        },
        body: "{}"
      }
    );

    if (!response.ok) {
      // Do not expose credentials or raw database internals to public clients.
      return res.status(502).json({
        error: "Catalog database unavailable",
        status: response.status,
        setup: "Check that database/setup.sql was executed successfully in Supabase."
      });
    }

    const applications = await response.json();
    if (!Array.isArray(applications)) {
      return res.status(502).json({ error: "Catalog returned an unexpected response" });
    }

    return res.status(200).json({ applications });
  } catch {
    return res.status(502).json({ error: "Catalog service unavailable" });
  }
}
