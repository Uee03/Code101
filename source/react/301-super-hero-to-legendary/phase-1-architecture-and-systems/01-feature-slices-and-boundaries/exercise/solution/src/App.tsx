import { useState } from 'react';
import { NoteBox } from '@/features/notes';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);
  const teamName = team?.name ?? 'Unknown team';

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={teamName} />
      </Card>
      <NoteBox teamName={teamName} />
    </main>
  );
}
