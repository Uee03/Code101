import { useState } from 'react';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={team?.name ?? 'Unknown team'} />
      </Card>
      {/* TODO 4: render the NoteBox from '@/features/notes' here and pass the team name. */}
    </main>
  );
}
