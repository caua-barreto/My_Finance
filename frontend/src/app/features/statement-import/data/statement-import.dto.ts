import type { ProposalDto } from '../../proposals/data/proposal.dto';
import type { StatementSource } from '../models/statement-import.model';

/** Resposta de POST /api/importacao. */
export interface StatementImportResultDto {
  propostas: ProposalDto[];
  avisos: string[];
  origem: StatementSource;
}
