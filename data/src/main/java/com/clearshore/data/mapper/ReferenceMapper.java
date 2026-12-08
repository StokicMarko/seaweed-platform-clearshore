package com.clearshore.data.mapper;

import com.clearshore.data.entity.ReferenceAdjustment;
import com.clearshore.data.generated.ReferenceProto;
import com.clearshore.data.repository.ReferenceAdjustmentRepository.ReferenceTotalView;

public final class ReferenceMapper {

  private ReferenceMapper() {
  }

  public static ReferenceProto.ReferenceTotal toProto(ReferenceTotalView total) {
    return ReferenceProto.ReferenceTotal.newBuilder()
        .setTotalKm(total.getTotalKm().doubleValue())
        .setYearsOfExperience(total.getYearsOfExperience())
        .build();
  }

  public static ReferenceProto.ReferenceAdjustment toProto(ReferenceAdjustment adjustment) {
    return ReferenceProto.ReferenceAdjustment.newBuilder()
        .setId(adjustment.getId())
        .setKilometersChanged(adjustment.getKilometersChanged())
        .setPublishedAt(CommonMapper.toTimestamp(adjustment.getPublishedAt()))
        .build();
  }
}