-- Run this as a separate statement, after the insert demo: the trigger stamps a later time.
update public.tasks set title = 'Trigger demo (edited)' where title = 'Trigger demo';

select title, updated_at > created_at as touched
from public.tasks
where title like 'Trigger demo%';
