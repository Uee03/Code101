import { useState } from 'react';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamName: string };

export function NoteBox({ teamName }: NoteBoxProps) {
  const [note, setNote] = useState('');

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
