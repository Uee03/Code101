const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

// TODO 1: build a URL object from `url` (new URL(...)) and store it in `parsed`.
const parsed = undefined;

const response = await fetch(`${url}/auth/v1/health`, { headers: { apikey: key } });

// TODO 2: print "Host: " followed by parsed.host
// TODO 3: print "Healthy: " followed by true when response.ok is true, otherwise false
