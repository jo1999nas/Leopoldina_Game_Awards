export interface UserResponse {
  id: string;
  userName: string;
  email: string;
  roles: string[];
}

export interface GenreResponse {
  id: string;
  name: string;
}

export interface GameResponse {
  id: string;
  name: string;
  releaseYear: number;
  genreId: string;
  genreName: string;
  isActive: boolean;
}

export interface CategoryResponse {
  id: string;
  name: string;
  description: string;
  genreId: string | null;
  genreName: string | null;
  isActive: boolean;
}

export interface CategoryAwardResponse {
  id: string;
  categoryId: string;
  categoryName: string;
  genreId: string | null;
  genreName: string | null;
}

export interface EditionResponse {
  id: string;
  year: number;
  name: string;
  createdAt: string;
  categories: CategoryAwardResponse[];
}

export type EffectiveRoundStatus =
  | 'Scheduled'
  | 'Open'
  | 'Closed'
  | 'Tallied'
  | 'Published'
  | 'Voided';

export interface ElectionResponse {
  id: string;
  categoryAwardId: string;
  editionId: string;
  editionYear: number;
  editionName: string;
  categoryId: string;
  categoryName: string;
  type: 'Nomination' | 'Final';
  status: string;
  effectiveStatus: EffectiveRoundStatus;
  opensAt: string | null;
  closesAt: string | null;
  talliedAt: string | null;
  resultsPublishedAt: string | null;
  optionCount: number;
}

export interface RoundOptionResponse {
  id: string;
  gameId: string;
  gameName: string;
  releaseYear: number;
  genreName: string;
}

export interface ParticipationResponse {
  hasVoted: boolean;
  submittedAt: string | null;
}

export interface VoteConfirmationResponse {
  votingRoundId: string;
  submittedAt: string;
}

export interface ParticipationHistoryItem {
  votingRoundId: string;
  editionYear: number;
  editionName: string;
  categoryName: string;
  type: 'Nomination' | 'Final';
  submittedAt: string;
}

export interface ElectionStatsResponse {
  votingRoundId: string;
  totalParticipants: number;
}

export interface ResultEntryResponse {
  gameId: string;
  gameName: string;
  releaseYear: number;
  genreName: string;
  points: number | null;
  voteCount: number | null;
  position: number | null;
  isWinner: boolean;
}

export interface TallyResponse {
  votingRoundId: string;
  type: 'Nomination' | 'Final';
  status: string;
  talliedAt: string;
  finalElectionId: string | null;
  entries: ResultEntryResponse[];
}

export interface ElectionResultsResponse {
  votingRoundId: string;
  editionYear: number;
  editionName: string;
  categoryId: string;
  categoryName: string;
  type: 'Nomination' | 'Final';
  publishedAt: string;
  entries: ResultEntryResponse[];
}

export interface CategoryWinnerResponse {
  editionYear: number;
  editionName: string;
  votingRoundId: string;
  winners: ResultEntryResponse[];
}