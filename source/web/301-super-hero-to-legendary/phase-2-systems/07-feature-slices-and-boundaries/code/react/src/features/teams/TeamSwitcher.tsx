import type { Team } from './teams';

type TeamSwitcherProps = {
  teams: Team[];
  selectedId: string;
  onSelect: (id: string) => void;
};

export function TeamSwitcher({ teams, selectedId, onSelect }: TeamSwitcherProps) {
  return (
    <label>
      Team{' '}
      <select value={selectedId} onChange={(event) => onSelect(event.target.value)}>
        {teams.map((team) => (
          <option key={team.id} value={team.id}>
            {team.name}
          </option>
        ))}
      </select>
    </label>
  );
}
