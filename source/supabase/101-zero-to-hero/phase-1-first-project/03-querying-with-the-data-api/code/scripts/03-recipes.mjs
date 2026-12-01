import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY);

const all = await supabase.from('recipes').select('id, title, minutes').order('id');
console.log('All recipes:', all.data.length);

const quick = await supabase
  .from('recipes')
  .select('title, minutes')
  .eq('vegetarian', true)
  .lte('minutes', 30)
  .order('minutes', { ascending: true });
console.log('Quick vegetarian recipes:');
for (const recipe of quick.data) {
  console.log(`- ${recipe.title} (${recipe.minutes} min)`);
}

const firstTwo = await supabase.from('recipes').select('title').order('title').limit(2);
console.log('First two by title:', firstTwo.data.map((recipe) => recipe.title).join(', '));

const plainUrl = `${process.env.SUPABASE_URL}/rest/v1/recipes?select=title,minutes&vegetarian=eq.true&minutes=lte.30&order=minutes.asc`;
const raw = await fetch(plainUrl, { headers: { apikey: process.env.SUPABASE_PUBLISHABLE_KEY } });
console.log('Same question as a plain URL:', raw.status, JSON.stringify(await raw.json()));

const attempt = await supabase.from('recipes').insert({ title: 'Secret sauce', minutes: 5 });
console.log('Insert as a visitor:', attempt.error ? `${attempt.error.code} ${attempt.error.message}` : 'worked');
