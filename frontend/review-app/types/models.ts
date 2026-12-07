export interface RegisterModel {
  password: string;
  email: string;
}

export interface LoginModel {
  email: string;
  password: string;
}

export interface ItemModel {
  id: number;
  name: string;
  description?: string | null;
  releaseDate?: string | null;
  /** Absolute http(s) address of the cover art, or null when there is none. */
  imageUrl?: string | null;
  /** Genre names in the order the administrator picked them; empty when none. */
  genres: string[];
  categoryId: number;
  categoryName: string;
  averageRating?: number;
  reviewCount?: number;
}

/**
 * One entry of the shared genre catalogue. The admin item form searches this
 * list; the name is what an item submits, the id keeps the entry stable.
 */
export interface GenreModel {
  id: number;
  name: string;
}

export interface GenreManagementModel extends GenreModel {
  itemCount: number;
}

export interface ItemInput {
  name: string;
  description?: string;
  releaseDate?: string;
  imageUrl?: string;
  genres: string[];
  categoryId: number;
}

/**
 * One choice of the administrator's item picker. Only the label and the id
 * travel, so the list stays small however large the catalogue grows.
 */
export interface ItemOptionModel {
  id: number;
  name: string;
  categoryName: string;
}

export interface CategoryModel {
  id: number;
  name: string;
}

/**
 * One poster candidate from the administrator's image search. Nothing here is
 * stored: picking one copies its address into the item's image URL field. The
 * provider's own id stays available so a later feature can ask about the same
 * record without searching by title.
 */
export interface ImageCandidateModel {
  title: string;
  year?: number | null;
  imageUrl: string;
  sourceName: string;
  externalId?: string | null;
}

/**
 * An account as the admin screen sees it. The API never sends the password
 * material, only the role.
 */
export interface UserModel {
  id: number;
  username: string;
  email: string;
  role: "User" | "Admin";
  createdAt: string;
}

/** One page of the admin user list, from the paginated endpoint. */
export interface UserPageModel {
  items: UserModel[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface UserProfileModel {
  id: number;
  username: string;
  email: string;
  role: "User" | "Admin";
  imageUrl?: string | null;
  createdAt: string;
  /** Null until the account changes its handle; then the 30-day clock starts. */
  usernameChangedAt?: string | null;
}

export interface ReviewModel {
  id: number;
  title: string;
  review?: string | null;
  rating: number;
  createdAt: string;
  userId: number;
  username?: string | null;
  userImageUrl?: string | null;
  /** True after the author deleted their account; no profile link exists. */
  isDeleted?: boolean;
  itemId: number;
}

export interface WatchlistModel {
  id: number;
  userId: number;
  itemId: number;
  createdAt: string;
  item?: {
    name: string;
    description?: string | null;
    releaseDate?: string | null;
    imageUrl?: string | null;
    categoryId: number;
    categoryName: string;
    averageRating: number;
    reviewCount: number;
  } | null;
}

export interface ReviewInput {
  title: string;
  review?: string;
  rating: number;
  itemId?: number;
}

/**
 * Another account as its public profile reads it. The API deliberately leaves
 * the e-mail address out of this model.
 */
export interface PublicUserProfileModel {
  id: number;
  username: string;
  imageUrl?: string | null;
  createdAt: string;
}

export interface UserListItemModel {
  id: number;
  itemId: number;
  createdAt: string;
  name: string;
  description?: string | null;
  releaseDate?: string | null;
  imageUrl?: string | null;
  categoryId: number;
  categoryName: string;
  averageRating: number;
  reviewCount: number;
}

/** A named collection the user builds themselves, with its entries. */
export interface UserListModel {
  id: number;
  name: string;
  userId: number;
  username?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  items: UserListItemModel[];
  itemCount: number;
}
