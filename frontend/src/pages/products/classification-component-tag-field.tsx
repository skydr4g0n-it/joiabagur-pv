import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link2, Sparkles, UserPlus, X } from 'lucide-react';
import { toast } from 'sonner';

import {
  Tooltip,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger,
} from '@/components/ui/tooltip';
import { cn } from '@/lib/utils';
import { componentService } from '@/services/component.service';
import type { CatalogClassificationComponentTag } from '@/types/catalog-classification.types';
import type { ProductComponentKindCode } from '@/types/catalog-classification.types';
import type { ProductComponent } from '@/types/component.types';

/** API origins plus reviewer picks from search (frontend only). */
export type ClassificationTagDisplayOrigin = 'assigned' | 'suggested' | 'manual';

const ORIGIN_META: Record<
  ClassificationTagDisplayOrigin,
  { label: string; hint: string; Icon: typeof Link2 }
> = {
  assigned: {
    label: 'En producto',
    hint: 'Ya asignado en la ficha del producto',
    Icon: Link2,
  },
  suggested: {
    label: 'Propuesta',
    hint: 'Inferido por el análisis de clasificación',
    Icon: Sparkles,
  },
  manual: {
    label: 'Añadido',
    hint: 'Seleccionado manualmente en esta revisión',
    Icon: UserPlus,
  },
};

const CHIP_STYLES: Record<ClassificationTagDisplayOrigin, string> = {
  assigned:
    'border-border bg-muted/80 text-foreground',
  suggested:
    'border-primary/35 bg-primary/10 text-primary',
  manual:
    'border-amber-500/45 bg-amber-500/15 text-amber-950 dark:text-amber-100',
};

interface ClassificationComponentTagFieldProps {
  label: string;
  kind: ProductComponentKindCode;
  /** Stable key (e.g. product id) to reset manual-origin tracking when the row changes. */
  resetKey: string;
  tags: CatalogClassificationComponentTag[];
  selectedIds: string[];
  onChange: (ids: string[]) => void;
}

export function ClassificationComponentTagField({
  label,
  kind,
  resetKey,
  tags,
  selectedIds,
  onChange,
}: ClassificationComponentTagFieldProps) {
  const [query, setQuery] = useState('');
  const [searching, setSearching] = useState(false);
  const [searchResults, setSearchResults] = useState<ProductComponent[]>([]);
  const [showDropdown, setShowDropdown] = useState(false);
  const [manualIds, setManualIds] = useState<Set<string>>(() => new Set());
  const [extraDescriptions, setExtraDescriptions] = useState<Map<string, string>>(
    () => new Map(),
  );
  const containerRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setManualIds(new Set());
    setExtraDescriptions(new Map());
    setQuery('');
    setSearchResults([]);
    setShowDropdown(false);
  }, [resetKey]);

  const apiOriginById = useMemo(() => {
    const map = new Map<string, CatalogClassificationComponentTag['origin']>();
    for (const tag of tags) {
      map.set(tag.id, tag.origin);
    }
    return map;
  }, [tags]);

  const resolveDisplayOrigin = useCallback(
    (id: string): ClassificationTagDisplayOrigin => {
      if (manualIds.has(id)) {
        return 'manual';
      }
      const api = apiOriginById.get(id);
      if (api === 'assigned') {
        return 'assigned';
      }
      if (api === 'suggested') {
        return 'suggested';
      }
      return 'manual';
    },
    [apiOriginById, manualIds],
  );

  const resolveDescription = useCallback(
    (id: string): string => {
      const fromApi = tags.find((t) => t.id === id)?.description;
      if (fromApi) {
        return fromApi;
      }
      return extraDescriptions.get(id) ?? id.slice(0, 8);
    },
    [extraDescriptions, tags],
  );

  const selectedChips = useMemo(
    () =>
      selectedIds.map((id) => ({
        id,
        description: resolveDescription(id),
        origin: resolveDisplayOrigin(id),
      })),
    [resolveDescription, resolveDisplayOrigin, selectedIds],
  );

  useEffect(() => {
    if (query.trim().length < 2) {
      setSearchResults([]);
      setShowDropdown(false);
      return;
    }

    let cancelled = false;
    const timer = window.setTimeout(async () => {
      setSearching(true);
      try {
        const results = await componentService.searchComponents(query.trim(), kind);
        if (cancelled) {
          return;
        }
        const selected = new Set(selectedIds);
        setSearchResults(results.filter((r) => !selected.has(r.id)));
        setShowDropdown(true);
      } catch {
        if (!cancelled) {
          setSearchResults([]);
          toast.error('No se pudo buscar componentes.');
        }
      } finally {
        if (!cancelled) {
          setSearching(false);
        }
      }
    }, 300);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [query, kind, selectedIds]);

  const addComponent = (component: ProductComponent) => {
    if (selectedIds.includes(component.id)) {
      return;
    }
    setExtraDescriptions((prev) => new Map(prev).set(component.id, component.description));
    setManualIds((prev) => new Set(prev).add(component.id));
    onChange([...selectedIds, component.id]);
    setQuery('');
    setSearchResults([]);
    setShowDropdown(false);
    inputRef.current?.focus();
  };

  const remove = (id: string) => {
    onChange(selectedIds.filter((candidate) => candidate !== id));
    setManualIds((prev) => {
      if (!prev.has(id)) {
        return prev;
      }
      const next = new Set(prev);
      next.delete(id);
      return next;
    });
  };

  return (
    <TooltipProvider delayDuration={300}>
    <div className="space-y-1.5">
      <div className="flex items-center justify-between gap-2">
        <label className="text-sm font-medium leading-none">{label}</label>
        <span className="text-[11px] text-muted-foreground">
          Buscar y elegir en la lista
        </span>
      </div>

      <div className="relative" ref={containerRef}>
        <div
          role="combobox"
          aria-expanded={showDropdown}
          className={cn(
            'flex min-h-10 w-full flex-wrap items-center gap-1.5 rounded-md border border-input bg-background px-2 py-1.5',
            'focus-within:ring-2 focus-within:ring-ring focus-within:ring-offset-2 focus-within:ring-offset-background',
          )}
          onClick={() => inputRef.current?.focus()}
        >
          {selectedChips.map((chip) => {
            const meta = ORIGIN_META[chip.origin];
            const Icon = meta.Icon;
            return (
              <Tooltip key={chip.id}>
                <TooltipTrigger asChild>
                  <span
                    data-tag-origin={chip.origin}
                    className={cn(
                      'inline-flex max-w-full items-center gap-1 rounded-md border px-2 py-0.5 text-xs font-medium',
                      CHIP_STYLES[chip.origin],
                    )}
                  >
                    <Icon className="h-3 w-3 shrink-0 opacity-80" aria-hidden />
                    <span className="truncate">{chip.description}</span>
                    <button
                      type="button"
                      className="rounded-sm p-0.5 hover:bg-black/10 dark:hover:bg-white/10"
                      onClick={(e) => {
                        e.stopPropagation();
                        remove(chip.id);
                      }}
                      aria-label={`Quitar ${chip.description}`}
                    >
                      <X className="h-3 w-3" />
                    </button>
                  </span>
                </TooltipTrigger>
                <TooltipContent side="top" className="text-xs">
                  <p className="font-medium">{meta.label}</p>
                  <p className="text-muted-foreground">{meta.hint}</p>
                </TooltipContent>
              </Tooltip>
            );
          })}

          <input
            ref={inputRef}
            type="text"
            value={query}
            placeholder={
              selectedChips.length === 0
                ? 'Escriba al menos 2 caracteres…'
                : 'Añadir otro…'
            }
            className="min-w-[120px] flex-1 border-0 bg-transparent text-sm outline-none placeholder:text-muted-foreground"
            onChange={(e) => setQuery(e.target.value)}
            onFocus={() => {
              if (searchResults.length > 0 && query.trim().length >= 2) {
                setShowDropdown(true);
              }
            }}
            onBlur={() => {
              window.setTimeout(() => setShowDropdown(false), 150);
            }}
            onKeyDown={(e) => {
              if (e.key === 'Escape') {
                setShowDropdown(false);
                setQuery('');
              }
            }}
          />
        </div>

        {showDropdown && query.trim().length >= 2 && (
          <ul
            role="listbox"
            className="absolute z-50 mt-1 max-h-48 w-full overflow-auto rounded-md border border-border bg-popover p-1 text-popover-foreground shadow-md"
          >
            {searching && searchResults.length === 0 ? (
              <li className="px-3 py-2 text-sm text-muted-foreground">Buscando…</li>
            ) : searchResults.length === 0 ? (
              <li className="px-3 py-2 text-sm text-muted-foreground">
                Sin coincidencias activas para este tipo
              </li>
            ) : (
              searchResults.map((item) => (
                <li key={item.id}>
                  <button
                    type="button"
                    role="option"
                    className="flex w-full rounded-sm px-3 py-2 text-left text-sm hover:bg-accent hover:text-accent-foreground"
                    onMouseDown={(e) => e.preventDefault()}
                    onClick={() => addComponent(item)}
                  >
                    {item.description}
                  </button>
                </li>
              ))
            )}
          </ul>
        )}
      </div>
    </div>
    </TooltipProvider>
  );
}

export function ClassificationTagOriginLegend() {
  const entries: ClassificationTagDisplayOrigin[] = ['assigned', 'suggested', 'manual'];

  return (
    <div className="flex flex-wrap gap-3 text-[11px] text-muted-foreground">
      {entries.map((origin) => {
        const meta = ORIGIN_META[origin];
        const Icon = meta.Icon;
        return (
          <span key={origin} className="inline-flex items-center gap-1.5">
            <span
              className={cn(
                'inline-flex items-center gap-1 rounded-md border px-1.5 py-0.5 font-medium',
                CHIP_STYLES[origin],
              )}
            >
              <Icon className="h-2.5 w-2.5" aria-hidden />
              {meta.label}
            </span>
          </span>
        );
      })}
    </div>
  );
}