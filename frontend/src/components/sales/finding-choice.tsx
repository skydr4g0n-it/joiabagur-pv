import { Label } from '@/components/ui/label';
import {
  emptyFindingLabel,
  findingSelectorVisible,
  type FindingChoice,
  type FindingOption,
} from '@/lib/finding-price';

interface FindingChoiceFieldProps {
  pieceTypeCode: string | null;
  selectionEnabled: boolean;
  options: FindingOption[];
  choice: FindingChoice | null;
  onChange: (choice: FindingChoice) => void;
}

export function FindingChoiceField({
  pieceTypeCode,
  selectionEnabled,
  options,
  choice,
  onChange,
}: FindingChoiceFieldProps) {
  if (!findingSelectorVisible(selectionEnabled, options) || !choice) return null;
  const emptyLabel = emptyFindingLabel(pieceTypeCode) ?? 'Sin componente';
  const inStock = options.filter((option) => option.quantity > 0);
  const value = choice.declinedFinding || !choice.componentId ? '' : choice.componentId;

  return (
    <div className="space-y-1">
      <Label htmlFor="finding-choice">Componente</Label>
      <select
        id="finding-choice"
        aria-label={emptyLabel}
        className="flex h-9 w-full rounded-md border border-input bg-background px-3 text-sm"
        value={value}
        onChange={(event) => {
          const next = event.target.value;
          onChange(
            next
              ? { componentId: next, declinedFinding: false }
              : { componentId: null, declinedFinding: true },
          );
        }}
      >
        <option value="">{emptyLabel}</option>
        {inStock.map((option) => (
          <option key={option.id} value={option.id}>
            {option.description}
          </option>
        ))}
      </select>
    </div>
  );
}
