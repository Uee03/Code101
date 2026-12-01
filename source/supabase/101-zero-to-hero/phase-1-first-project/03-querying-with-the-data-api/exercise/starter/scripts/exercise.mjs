import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY);

// TODO 1: ask for the title of every recipe that is NOT vegetarian (use .eq('vegetarian', false)).
const meat = await supabase.from('recipes').select('title');
console.log('Not vegetarian:', meat.data.map((recipe) => recipe.title).join(', '));

// TODO 2: ask for the title of every recipe whose title contains "soup", ignoring capitals.
//         Use .ilike('title', '%soup%').
const soups = await supabase.from('recipes').select('title');
console.log('Soups:', soups.data.map((recipe) => recipe.title).join(', '));
