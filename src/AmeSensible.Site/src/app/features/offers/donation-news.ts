import { Offer } from '../../core/api/models';

/** What the donor is told about a donation received by an intermediary (translation key). */
export function newsKey(offer: Offer): string {
  switch (offer.status) {
    case 'Distributed':
      return 'offers.news.distributed';
    case 'Lost':
      return 'offers.news.lost';
    default:
      return 'offers.news.received';
  }
}

/** The date used by `newsKey`. */
export function newsDate(offer: Offer): string | null {
  return offer.status === 'Distributed' ? offer.distributedAt : offer.receivedAt;
}

/** The holder should have told what became of the donation. */
export function isNewsOverdue(offer: Offer, now = Date.now()): boolean {
  return !!offer.newsExpectedAt && Date.parse(offer.newsExpectedAt) <= now;
}
