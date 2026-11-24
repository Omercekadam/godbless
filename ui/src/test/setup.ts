import { beforeEach } from 'vitest'

// Testler arasi sizinti olmasin: gizli mod sessionStorage'da tutuluyor.
beforeEach(() => sessionStorage.clear())
