const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

async function check(name, path, headers) {
  const response = await fetch(`${url}${path}`, { headers });
  console.log(`${name}: HTTP ${response.status}`);
  return response;
}

await check('Auth health with a key', '/auth/v1/health', { apikey: key });
await check('Auth health without a key', '/auth/v1/health', {});
const settings = await check('Auth settings', '/auth/v1/settings', { apikey: key });
const body = await settings.json();
console.log('Email sign-in enabled:', body.external.email);
