const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

const response = await fetch(`${url}/auth/v1/health`, { headers: { apikey: key } });
const body = await response.json();

console.log(`Project URL: ${url}`);
console.log(`Auth service answered with HTTP ${response.status}`);
console.log(`Auth service name: ${body.name}`);
