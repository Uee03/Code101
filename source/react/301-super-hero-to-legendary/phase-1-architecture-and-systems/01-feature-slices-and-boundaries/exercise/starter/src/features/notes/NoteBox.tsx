import { useState } from 'react';
// TODO 2: once lint rejects this import, receive teamName as a prop (the app layer knows both slices).
import { teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamId: string };

export function NoteBox({ teamId }: NoteBoxProps) {
  const [note, setNote] = useState('');
  const teamName = teams.find((team) => team.id === teamId)?.name ?? 'Unknown team';

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
