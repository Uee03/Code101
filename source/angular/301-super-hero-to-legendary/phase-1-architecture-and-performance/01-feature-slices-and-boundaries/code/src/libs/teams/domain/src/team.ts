export interface Team {
  readonly id: string;
  readonly name: string;
}

export const TEAMS: readonly Team[] = [
  { id: 'platform', name: 'Platform' },
  { id: 'web', name: 'Web' }
];
