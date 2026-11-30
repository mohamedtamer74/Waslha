export const balanceDirections = { balanced: 0, credit: 1, debit: 2 } as const;
export type BalanceDirection = typeof balanceDirections[keyof typeof balanceDirections];

export function balanceLabel(direction: BalanceDirection): string {
  return direction === balanceDirections.credit ? 'دائن'
    : direction === balanceDirections.debit ? 'مدين' : 'متوازن';
}
