
export default async function handler(req, res) {
  res.setHeader("Cache-Control", "no-store");

  if (req.method !== "GET") {
    res.setHeader("Allow", "GET");
    return res.status(405).json({ error: "Method not allowed" });
  }

  const { SUPABASE_URL, SUPABASE_ANON_KEY } = process.env;

  if (!SUPABASE_URL || !SUPABASE_ANON_KEY) {
    return res.status(500).json({
      error: "Catalog service is not configured"
    });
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
      return res.status(502).json({
        error: "Catalog database unavailable",
        status: response.status
      });
    }

    const catalog = await response.json();

    // Compatibilitate cu formatul actual Supabase
    const applications = Array.isArray(catalog)
      ? catalog
      : catalog?.applications;

    const updates = Array.isArray(catalog?.updates)
      ? catalog.updates
      : [];

    if (!Array.isArray(applications)) {
      return res.status(502).json({
        error: "Invalid catalog format"
      });
    }

    return res.status(200).json({
      applications,
      updates
    });

  } catch (error) {
    console.error("Catalog error:", error);

    return res.status(502).json({
      error: "Catalog service unavailable"
    });
  }
}
