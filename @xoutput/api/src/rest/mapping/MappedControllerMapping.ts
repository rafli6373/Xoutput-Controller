export interface InputMapperDto {
  device: string;
  inputId: number;
  minValue: number;
  maxValue: number;
}

export interface InputMappingSlotDto {
  centerPoint: number;
  mappers: InputMapperDto[];
}

export interface ForceFeedbackMapperDto {
  device: string;
  inputId: number;
  big: boolean;
}

export interface UpdateMappedControllerMappingRequest {
  name?: string;
  inputMapping: Record<string, InputMappingSlotDto>;
  forceFeedbackMapping: ForceFeedbackMapperDto[];
}

export interface MappedControllerMappingDto {
  id: string;
  name: string;
  deviceType: string;
  emulator?: string;
  active: boolean;
  inputMapping: Record<string, InputMappingSlotDto>;
  forceFeedbackMapping: ForceFeedbackMapperDto[];
}
