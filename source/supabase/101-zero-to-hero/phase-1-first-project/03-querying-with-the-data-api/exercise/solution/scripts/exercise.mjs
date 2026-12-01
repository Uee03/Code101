import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY);

const meat = await supabase.from('recipes').select('title').eq('vegetarian', false);
console.log('Not vegetarian:', meat.data.map((recipe) => recipe.title).join(', '));

const soups = await supabase.from('recipes').select('title').ilike('title', '%soup%');
console.log('Soups:', soups.data.map((recipe) => recipe.title).join(', '));

const page = await supabase.from('recipes').select('title').order('id').range(2, 3);
console.log('Rows 3 and 4:', page.data.map((recipe) => recipe.title).join(', '));
