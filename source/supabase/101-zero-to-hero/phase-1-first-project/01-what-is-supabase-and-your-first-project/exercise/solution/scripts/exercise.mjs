const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

const parsed = new URL(url);

const response = await fetch(`${url}/auth/v1/health`, { headers: { apikey: key } });

console.log(`Host: ${parsed.host}`);
console.log(`Healthy: ${response.ok}`);
